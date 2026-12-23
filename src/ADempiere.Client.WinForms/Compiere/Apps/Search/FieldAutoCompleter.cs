using System.Data.Common;
using Adempiere.Exceptions;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Search;

/// <summary>
/// Lookup auto-completion popup: as the user types into a lookup field, a filtered list of matching records pops up under
/// the caret, can be walked with the arrow keys, accepted with ENTER and clicked with the mouse. Port of
/// <c>org.compiere.apps.search.FieldAutoCompleter</c> (by Santhosh Kumar T, with the timed triggering/refactoring of Teo
/// Sarca, Cristina Ghita and METAS GROUP).
/// </summary>
/// <remarks>
/// <para>Java is an abstract helper installed on a <c>JTextComponent</c>: a <c>JList</c> in a <c>JPopupMenu</c>, a Swing
/// <c>Timer</c> that delays the popup while the user types, document events for the text changes, and keyboard actions for
/// DOWN/UP/ESCAPE/ENTER. The port keeps that state machine on the ported controls — the list is a
/// <see cref="ListBox"/> hosted by a <see cref="ContextMenuStrip"/>, the delay is a
/// <see cref="System.Windows.Forms.Timer"/>, and the text changes come from the ported
/// <see cref="CTextField"/>'s <see cref="Control.TextChanged"/> event — exactly as the ported <c>AutoCompleter</c>
/// does.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextComponent</c> → the ported <see cref="CTextField"/> (the port's single-line editable text component; Java's
/// <c>instanceof JTextField</c> special cases are therefore always true and applied unconditionally, as in
/// <c>AutoCompleter</c>).</item>
/// <item><c>JList</c> → <see cref="ListBox"/>; <c>setVisibleRowCount(n)</c> has no WinForms counterpart, so the popup's list
/// height is computed from <c>n</c> item heights (<see cref="SetVisibleRowCount"/>);
/// <c>ensureIndexIsVisible</c> → <see cref="ListBox.TopIndex"/> arithmetic in <see cref="EnsureIndexIsVisible"/>;
/// <c>getSelectedIndex</c>/<c>setSelectedIndex</c>/<c>getSelectedValue</c>/<c>setListData</c>/
/// <c>getModel().getSize()</c>/<c>getModel().getElementAt(i)</c> → <see cref="ListBox.SelectedIndex"/>/
/// <see cref="ListBox.SelectedItem"/>/<see cref="ListBox.Items"/> (its <c>Count</c> and indexer).
/// <c>setRequestFocusEnabled(false)</c>/<c>setFocusable(false)</c> → <see cref="Control.TabStop"/> off.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; the Java scroll-pane wrapper around the list becomes a
/// <see cref="ToolStripControlHost"/> hosting the list box (a tool strip hosts one control, so no scroll pane is needed —
/// the list box scrolls itself). <c>setBorder(BorderFactory.createLineBorder(Color.black))</c> has no tool-strip
/// counterpart (the strip paints its own border); <c>setVisible(false)</c> → <see cref="ToolStripDropDown.Close()"/>;
/// <c>setMinimumSize</c> → the list box's own size; <c>show(Component, x, y)</c> →
/// <see cref="ContextMenuStrip.Show(Control, Point)"/>.</item>
/// <item><c>registerKeyboardAction(action, KeyStroke, WHEN_FOCUSED)</c> → the field's <see cref="Control.KeyDown"/> handler:
/// the ported <see cref="CTextField"/> is not a Swing input map, so the keys are matched and suppressed in one handler. The
/// Java ENTER action was registered while the popup was visible and unregistered by the
/// <c>PopupMenuListener.popupMenuWillBecomeInvisible</c> callback; the port tests <see cref="ToolStripDropDown.Visible"/>
/// in the same handler, and the two empty Java callbacks (<c>popupMenuWillBecomeVisible</c>/<c>popupMenuCanceled</c>) have
/// nothing to port.</item>
/// <item><c>DocumentListener</c> (<c>insertUpdate</c>/<c>removeUpdate</c>/<c>changedUpdate</c>) →
/// <see cref="Control.TextChanged"/> calling <see cref="ShowPopupDelayed"/>; the Java <c>changedUpdate</c> body was empty. The
/// Java listener was added for a <c>JTextField</c> in the constructor and for any other component only when the popup was
/// first shown; both cases are the one <c>TextChanged</c> subscription here.</item>
/// <item><c>Timer(PopupDelayMillis, ActionListener)</c> with <c>setRepeats(false)</c> → a
/// <see cref="System.Windows.Forms.Timer"/> whose tick stops itself after showing the popup once.</item>
/// <item><c>AbstractAction</c>s (<c>acceptAction</c>/<c>showAction</c>/<c>upAction</c>/<c>hidePopupAction</c>) → the private
/// methods <see cref="Accept"/>/<see cref="Show"/>/<see cref="Up"/>/<see cref="HidePopupAction"/>; their
/// <c>getClientProperty(AUTOCOMPLETER)</c> lookup becomes the field reference the instance already holds.</item>
/// <item><c>putClientProperty(AUTOCOMPLETER, this)</c> → <see cref="ClientProperties"/> under the same key, so the Java
/// property contract survives; Java's key is the canonical class name plus <c>"AUTOCOMPLETER"</c>, kept as
/// <see cref="AUTOCOMPLETER"/>.</item>
/// <item><c>textBox.getUI().modelToView(textBox, 0).x</c> (the left edge of the first character) has no counterpart on a
/// WinForms <see cref="TextBox"/>; the port measures the text before the caret with
/// <see cref="TextRenderer.MeasureText(IDeviceContext,string,Font)"/> and uses that width — the documented approximation
/// (the same one <c>AutoCompleter</c> records). <c>BadLocationException</c> cannot occur with the clamped position, so
/// Java's catch block has no port counterpart.</item>
/// <item><c>getCaretPosition()</c> → <see cref="TextBoxBase.SelectionStart"/> (the search start the SQL builder receives).
/// </item>
/// <item><c>DB.prepareStatement</c>/<c>DB.setParameters</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// with the parameter list the subclass fills, <see cref="SqlStatement.ExecuteReader"/>, and the JDBC-semantics accessors
/// of <see cref="JdbcRead"/> for the subclass (0-based ordinals). Java's <c>finally { DB.close(rs, pstmt); }</c> collapses
/// into the <c>using</c> declarations.</item>
/// <item><c>fetchUserObject(ResultSet)</c> → <see cref="FetchUserObject"/>(<see cref="DbDataReader"/>);
/// <c>getSelectSQL(String, int, List&lt;Object&gt;)</c> → <see cref="GetSelectSQL"/>(<see cref="string"/>,
/// <see cref="int"/>, <see cref="IList{T}"/> of <see cref="object"/>?).</item>
/// <item><c>java.sql.SQLException</c> → <see cref="Exception"/> (ADO.NET has no JDBC exception type); Java's
/// <c>throw new DBException(e, sql)</c> is kept with the ported <see cref="DBException"/>.</item>
/// <item><c>java.beans.PropertyChangeListener</c> → the nested <see cref="PropertyChangeListener"/> delegate, invoked with
/// the ported <see cref="PropertyChangeEvent"/>. Java registered it on the <c>JList</c>, which fires a <c>"model"</c> change
/// when <c>setListData</c> replaces its model; the port raises exactly that event from
/// <see cref="SetListData"/> (a WinForms <see cref="ListBox"/> has no property-change machinery of its own).</item>
/// <item><c>Util.stripDiacritics</c> is the ported <see cref="Compiere.Util.Util.StripDiacritics"/> (an identity port of
/// Java 5 behaviour); <c>String.toUpperCase</c> → <see cref="string.ToUpperInvariant"/>,
/// <c>startsWith</c>/<c>equalsIgnoreCase</c> → <see cref="string.StartsWith(string, StringComparison)"/>/
/// <see cref="string.Equals(string?,string?,StringComparison)"/> with <see cref="StringComparison.Ordinal"/>/
/// <see cref="StringComparison.OrdinalIgnoreCase"/>.</item>
/// <item><c>Util.isEmpty(getText(), true)</c> → <see cref="Compiere.Util.Util.IsEmpty(string?,bool)"/>; <c>Color</c> →
/// <see cref="Color"/>; <c>textBox.setBackground(Color)</c> → <see cref="Control.BackColor"/>;
/// <c>textBox.setToolTipText(String)</c> → a <see cref="ToolTip"/> provider
/// (<see cref="ToolTip.SetToolTip(Control,string)"/>), because a WinForms control has no tooltip property of its own.</item>
/// <item><c>MouseListener</c>: the port keeps the five public methods with the same names and .NET event arguments; the list
/// box's <see cref="Control.MouseClick"/> calls <see cref="MouseClicked"/> (Java's
/// <c>listBox.addMouseListener(this)</c>).</item>
/// <item><c>ITEM_More</c> is compared by identity in Java (<c>selected == ITEM_More</c>); the port keeps
/// <see cref="object.ReferenceEquals(object,object)"/> so a record whose display text happens to be <c>"..."</c> is not
/// mistaken for the placeholder.</item>
/// </list>
/// </remarks>
public abstract class FieldAutoCompleter
{
    /// <summary>Client-property key under which the completer registers itself on the field (Java <c>AUTOCOMPLETER</c>).</summary>
    private const string AUTOCOMPLETER = "org.compiere.apps.search.FieldAutoCompleterAUTOCOMPLETER";

    /// <summary>Delay before the popup is shown in milliseconds (Java <c>PopupDelayMillis</c>).</summary>
    private const int PopupDelayMillis = 500;

    /// <summary>Default minimum number of characters required to pop up (Java <c>DEFAULT_PopupMinimumChars</c>).</summary>
    public const int DEFAULT_PopupMinimumChars = 3;

    /// <summary>The placeholder that stands for "there are more rows than shown" (Java <c>ITEM_More</c>).</summary>
    public const string ITEM_More = "...";

    /// <summary>Default maximum number of items (Java <c>DEFAULT_MaxItems</c>).</summary>
    public const int DEFAULT_MaxItems = 7;

    /// <summary>Minimum number of characters required to pop up (Java <c>m_popupMinimumChars</c>).</summary>
    private int m_popupMinimumChars = DEFAULT_PopupMinimumChars;

    /// <summary>Maximum number of items, plus the "more" placeholder (Java <c>m_maxItems</c>).</summary>
    private int m_maxItems = DEFAULT_MaxItems;

    /// <summary>Logger (Java <c>log = CLogger.getCLogger(getClass())</c>).</summary>
    protected readonly CLogger log;

    /// <summary>The popup's list (Java <c>listBox</c>, package-private in Java so the subclasses configure it).</summary>
    protected readonly ListBox listBox = new();

    /// <summary>The field the completer is installed on (Java <c>textBox</c>, <c>protected</c>).</summary>
    protected readonly CTextField textBox;

    /// <summary>The field's background colour before the completer touched it (Java <c>bgColorDefault</c>).</summary>
    protected readonly Color bgColorDefault;

    /// <summary>The background used while the text matches no record (Java <c>bgColorNotMatched</c>).</summary>
    protected readonly Color bgColorNotMatched = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Error();	//	Java: new Color(230,200,200); the theme error colour is used instead

    /// <summary>The popup menu (Java <c>popup</c>).</summary>
    private readonly ContextMenuStrip popup = new();

    /// <summary>The host that puts the list box into the popup (the port's counterpart of the Java scroll pane).</summary>
    private readonly ToolStripControlHost listHost;

    /// <summary>The popup delay timer (Java <c>timer</c>).</summary>
    private readonly System.Windows.Forms.Timer timer;

    /// <summary>The user object of the matched record, or <see langword="null"/> (Java <c>m_userObject</c>).</summary>
    private object? m_userObject;

    /// <summary>Listeners of the list's "model" property change (Java <c>listBox.addPropertyChangeListener</c>).</summary>
    private readonly List<PropertyChangeListener> m_propertyChangeListeners = new();

    /// <summary>The tooltip provider that shows the matched record on the field (Java <c>textBox.setToolTipText</c>).</summary>
    private readonly ToolTip m_toolTip = new();

    /// <summary>
    /// Receives a property change of the popup's list (the port of <c>java.beans.PropertyChangeListener</c>, which has no
    /// .NET counterpart). Java registered the listeners on the <c>JList</c>; the port invokes them with the
    /// <c>"model"</c> event when the list data is replaced (see the class remarks).
    /// </summary>
    /// <param name="evt">the property change.</param>
    public delegate void PropertyChangeListener(PropertyChangeEvent evt);

    /// <summary>
    /// Creates the completer for a lookup field (Java <c>FieldAutoCompleter(JTextComponent)</c>).
    /// </summary>
    /// <param name="comp">the field to complete.</param>
    protected FieldAutoCompleter(CTextField comp)
    {
        log = CLogger.GetCLogger(GetType());
        textBox = comp;
        bgColorDefault = textBox.BackColor;
        ClientProperties.Put(textBox, AUTOCOMPLETER, this);

        //	Java wraps the list in a borderless scroll pane; a tool strip hosts the control directly instead.
        listHost = new ToolStripControlHost(listBox)
        {
            AutoSize = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        _ = popup.Items.Add(listHost);
        popup.ShowImageMargin = false;
        popup.AutoSize = false;

        //	Java: listBox.setFocusable(false); listBox.setRequestFocusEnabled(false).
        listBox.TabStop = false;
        listBox.IntegralHeight = false;
        listBox.MouseClick += OnListBoxMouseClick;
        SetMaxItems(DEFAULT_MaxItems);

        //	Java: new Timer(PopupDelayMillis, ...) with setRepeats(false).
        timer = new System.Windows.Forms.Timer { Interval = PopupDelayMillis };
        timer.Tick += OnTimerTick;

        //	Java: registerKeyboardAction(..., WHEN_FOCUSED) and the JTextField document listener.
        textBox.KeyDown += OnTextBoxKeyDown;
        textBox.TextChanged += OnTextBoxTextChanged;
    }

    /// <summary>Selects the next item in the list; it will not change the selection when the last item is already selected
    /// (Java <c>selectNextPossibleValue</c>).</summary>
    protected void SelectNextPossibleValue()
    {
        var si = listBox.SelectedIndex;
        if (si < listBox.Items.Count - 1)
        {
            listBox.SelectedIndex = si + 1;
            EnsureIndexIsVisible(si + 1);
        }
    }

    /// <summary>Selects the previous item in the list; it will not change the selection when the first item is already
    /// selected (Java <c>selectPreviousPossibleValue</c>).</summary>
    protected void SelectPreviousPossibleValue()
    {
        var si = listBox.SelectedIndex;
        if (si > 0)
        {
            listBox.SelectedIndex = si - 1;
            EnsureIndexIsVisible(si - 1);
        }
    }

    /// <summary>
    /// Whether <paramref name="str1"/> starts with <paramref name="str2"/>, ignoring case and trimming whitespace, after
    /// stripping diacritics (Java <c>startsWithIgnoreCase</c>).
    /// </summary>
    /// <param name="str1">the text to test.</param>
    /// <param name="str2">the prefix.</param>
    /// <returns>the flag.</returns>
    /// <remarks>Java dereferences both arguments (a <see langword="null"/> is a <c>NullPointerException</c>); the port
    /// throws <see cref="ArgumentNullException"/> at the same point.</remarks>
    protected static bool StartsWithIgnoreCase(string? str1, string? str2)
    {
        ArgumentNullException.ThrowIfNull(str1);
        ArgumentNullException.ThrowIfNull(str2);

        var s1 = (Compiere.Util.Util.StripDiacritics(str1.ToUpperInvariant()) ?? string.Empty).Trim();
        var s2 = (Compiere.Util.Util.StripDiacritics(str2.ToUpperInvariant()) ?? string.Empty).Trim();
        return s1.StartsWith(s2, StringComparison.Ordinal);
    }

    /// <summary>
    /// Called when the user accepts an item (Java <c>acceptedListItem</c>): the "more" placeholder (or no item) clears the
    /// user object, a record sets it and fills the field.
    /// </summary>
    /// <param name="selected">the accepted item.</param>
    protected virtual void AcceptedListItem(object? selected)
    {
        if (selected is null || ReferenceEquals(selected, ITEM_More))
        {
            SetUserObject(null);
            return;
        }

        SetUserObject(selected);
        textBox.Text = ConvertUserObjectForTextField(selected);
    }

    /// <summary>
    /// Rebuilds the list from the field's text by querying the database (Java <c>updateListData</c>).
    /// </summary>
    /// <returns>whether the popup should be shown.</returns>
    /// <exception cref="DBException">when the query fails — Java's <c>throw new DBException(e, sql)</c>.</exception>
    protected virtual bool UpdateListData()
    {
        var search = textBox.Text;
        var userObject = GetUserOject();
        if (userObject is not null && !IsMatching(userObject, search))
        {
            SetUserObject(null);
        }

        //
        var list = new List<object?>();
        var truncated = false;

        //	Load list from database.
        var parameters = new List<object?>();
        var sql = GetSelectSQL(search, textBox.SelectionStart, parameters);
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            var i = 0;
            while (rs.Read())
            {
                if (i > 0 && i > m_maxItems)
                {
                    list.Add(ITEM_More);
                    truncated = true;
                    break;
                }

                var o = FetchUserObject(rs);
                list.Add(o);
                i++;
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql, parameters);
        }

        SetListData(list);

        //	If there is no items on the list return false, to not show the pop-up.
        if (list.Count == 0)
        {
            return false;
        }

        //	If the list has only one item, but that item is not equals with the user object,
        //	return false to not show any popup.
        userObject = GetUserOject();
        if (!truncated && list.Count == 1 && userObject is not null && Equals(list[0], userObject))
        {
            log.Finest("nothing to do 1");
            return false;
        }

        //	If the first list item matched then select it.
        if (IsMatching(list[0], search))
        {
            SetUserObject(list[0]);
            return true;
        }

        //	List updated, we need to show the pop-up.
        return true;
    }

    /// <summary>
    /// Sets the user object of the matched record and colours the field (Java <c>setUserObject</c>): the not-matched colour
    /// while the text matches no record, the field's own colour once it does.
    /// </summary>
    /// <param name="userObject">the user object, or <see langword="null"/>.</param>
    public void SetUserObject(object? userObject)
    {
        m_userObject = userObject;
        textBox.BackColor = m_userObject is null && !Compiere.Util.Util.IsEmpty(GetText(), true)
            ? bgColorNotMatched
            : bgColorDefault;
        //
        //	Java: textBox.setToolTipText(userObject == null ? "" : userObject.toString()).
        m_toolTip.SetToolTip(textBox, userObject is null ? "" : userObject.ToString() ?? "");
    }

    /// <summary>The user object of the matched record, or <see langword="null"/> (Java <c>getUserOject</c> — the Java
    /// spelling is kept).</summary>
    /// <returns>the user object.</returns>
    public object? GetUserOject() => m_userObject;

    /// <summary>
    /// Converts a user object to the text shown in the field (Java <c>convertUserObjectForTextField</c>).
    /// </summary>
    /// <param name="userObject">the user object, or <see langword="null"/>.</param>
    /// <returns>the text.</returns>
    protected string ConvertUserObjectForTextField(object? userObject)
        => userObject is null ? "" : userObject.ToString() ?? "";

    /// <summary>
    /// Whether the user object matches the typed text, ignoring case and diacritics (Java <c>isMatching</c>).
    /// </summary>
    /// <param name="userObject">the user object, or <see langword="null"/>.</param>
    /// <param name="search">the typed text.</param>
    /// <returns>the flag.</returns>
    protected bool IsMatching(object? userObject, string? search)
    {
        if (userObject is null)
        {
            return false;
        }

        var s1 = Compiere.Util.Util.StripDiacritics(ConvertUserObjectForTextField(userObject));
        var s2 = Compiere.Util.Util.StripDiacritics(search);
        return string.Equals(s1, s2, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Builds the SQL that lists the matching records and fills the positional parameters (Java <c>getSelectSQL</c>).
    /// </summary>
    /// <param name="search">the typed text.</param>
    /// <param name="caretPosition">the caret position in the field.</param>
    /// <param name="parameters">the parameter list the implementation fills.</param>
    /// <returns>the SQL.</returns>
    protected abstract string GetSelectSQL(string? search, int caretPosition, IList<object?> parameters);

    /// <summary>
    /// Reads one matching record from the query's current row (Java <c>fetchUserObject(ResultSet)</c>).
    /// </summary>
    /// <param name="rs">the reader, positioned on the row.</param>
    /// <returns>the user object for the row.</returns>
    /// <exception cref="Exception">when the row cannot be read — Java's <c>SQLException</c> is unchecked in ADO.NET.</exception>
    protected abstract object? FetchUserObject(DbDataReader rs);

    /// <summary>Nothing to do (Java <c>mouseEntered</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public void MouseEntered(MouseEventArgs e)
    {
        //	nothing to do
    }

    /// <summary>Nothing to do (Java <c>mouseExited</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public void MouseExited(MouseEventArgs e)
    {
        //	nothing to do
    }

    /// <summary>Nothing to do (Java <c>mousePressed</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public void MousePressed(MouseEventArgs e)
    {
        //	nothing to do
    }

    /// <summary>Nothing to do (Java <c>mouseReleased</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public void MouseReleased(MouseEventArgs e)
    {
        //	nothing to do
    }

    /// <summary>
    /// Accepts the clicked list item (Java <c>mouseClicked</c>): the "more" placeholder (or no selection) clears the user
    /// object, a record hides the popup, sets the user object and fills the field.
    /// </summary>
    /// <param name="e">the mouse event.</param>
    public void MouseClicked(MouseEventArgs e)
    {
        if (e is null || ReferenceEquals(listBox.SelectedItem, ITEM_More) || listBox.SelectedItem is null)
        {
            SetUserObject(null);
            return;
        }

        popup.Close(); //	hide popup when an item is selected

        var selected = listBox.SelectedItem;
        SetUserObject(selected);
        textBox.Text = ConvertUserObjectForTextField(selected);
    }

    /// <summary>
    /// Registers a property-change listener for the list (Java <c>addPropertyChangeListener</c>).
    /// </summary>
    /// <param name="listener">the listener.</param>
    public void AddPropertyChangeListener(PropertyChangeListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        m_propertyChangeListeners.Add(listener);
    }

    /// <summary>
    /// Sets the maximum number of items and the popup's visible row count (Java <c>setMaxItems</c>).
    /// </summary>
    /// <param name="maxItems">the maximum number of items.</param>
    public void SetMaxItems(int maxItems)
    {
        m_maxItems = maxItems;
        SetVisibleRowCount(m_maxItems + 1);
    }

    /// <summary>The maximum number of items (Java <c>getMaxItems</c>).</summary>
    /// <returns>the maximum.</returns>
    public int GetMaxItems() => m_maxItems;

    /// <summary>The field's current text (Java <c>getText</c>).</summary>
    /// <returns>the text.</returns>
    public string GetText() => textBox.Text;

    /// <summary>
    /// Whether the completer is enabled. Java's implementation always returns <see langword="true"/>; the port keeps the
    /// method so subclasses can override it (as Java's <c>VLookupAutoCompleter</c> does).
    /// </summary>
    /// <returns><see langword="true"/>.</returns>
    public virtual bool IsEnabled() => true;

    /// <summary>Sets the minimum number of typed characters required to pop up (Java <c>setPopupMinimumChars</c>).</summary>
    /// <param name="popupMinimumChars">the number of characters.</param>
    public void SetPopupMinimumChars(int popupMinimumChars) => m_popupMinimumChars = popupMinimumChars;

    /// <summary>The minimum number of typed characters required to pop up (Java <c>getPopupMinimumChars</c>).</summary>
    /// <returns>the number of characters.</returns>
    public int GetPopupMinimumChars() => m_popupMinimumChars;

    /// <summary>Restarts the popup delay timer, or hides the popup for a too-short search (Java <c>showPopupDelayed</c>).</summary>
    private void ShowPopupDelayed()
    {
        if (!IsEnabled())
        {
            return;
        }

        log.Finest("showPopupDelayed..");

        //	Popup only if we have a minimum number of characters.
        var search = textBox.Text;
        if (search is not null && search.Trim().Length < m_popupMinimumChars)
        {
            popup.Close();
            return;
        }

        //
        //	Java: timer.setRepeats(false); timer.start() — the tick stops the timer itself.
        timer.Stop();
        timer.Start();
    }

    /// <summary>Shows the popup with the current list data, or hides it when there is nothing to show (Java <c>showPopup</c>).
    /// </summary>
    private void ShowPopup()
    {
        if (!IsEnabled())
        {
            return;
        }

        log.Finest("showPopup");
        popup.Close();
        if (textBox.Enabled && UpdateListData() && listBox.Items.Count != 0)
        {
            var size = listBox.Items.Count;
            SetVisibleRowCount(size < 10 ? size : 10);

            //	Java: x = textBox.getUI().modelToView(textBox, 0).x.
            var x = MeasureTextWidthBeforeCaret(0);
            SetPopupMinimumSize(textBox.Width);
            popup.Show(textBox, new Point(x, textBox.Height));
        }
        else
        {
            popup.Close();
        }

        _ = textBox.Focus();
    }

    /// <summary>Hides the popup (Java <c>hidePopup</c>).</summary>
    protected void HidePopup() => popup.Close();

    /// <summary>Accepts the selected (or first matching) list item and hides the popup (Java <c>acceptAction</c>).</summary>
    private void Accept()
    {
        if (!IsEnabled())
        {
            return;
        }

        popup.Close();
        if (listBox.SelectedItem is null)
        {
            var txt = textBox.Text;
            for (var index = 0; index < listBox.Items.Count; index++)
            {
                var element = listBox.Items[index];
                //	Java calls lm.getElementAt(index).toString(), which throws for a null element; the port skips it.
                if (element is not null && StartsWithIgnoreCase(element.ToString(), txt))
                {
                    AcceptedListItem(element);
                    break;
                }
            }
        }
        else
        {
            AcceptedListItem(listBox.SelectedItem);
        }
    }

    /// <summary>Shows the popup or walks to the next value when it is already visible (Java <c>showAction</c>).</summary>
    private void Show()
    {
        if (!textBox.Enabled || !IsEnabled())
        {
            return;
        }

        if (popup.Visible)
        {
            SelectNextPossibleValue();
        }
        else
        {
            ShowPopup();
        }
    }

    /// <summary>Walks to the previous value when the popup is visible (Java <c>upAction</c>).</summary>
    private void Up()
    {
        if (!textBox.Enabled || !IsEnabled())
        {
            return;
        }

        if (popup.Visible)
        {
            SelectPreviousPossibleValue();
        }
    }

    /// <summary>Hides the popup (Java <c>hidePopupAction</c>).</summary>
    private void HidePopupAction()
    {
        if (textBox.Enabled && IsEnabled())
        {
            popup.Close();
        }
    }

    /// <summary>
    /// Replaces the list's data and raises the <c>"model"</c> property change (Java <c>listBox.setListData(Object[])</c>).
    /// </summary>
    /// <param name="items">the items.</param>
    private void SetListData(IReadOnlyList<object?> items)
    {
        listBox.BeginUpdate();
        try
        {
            listBox.Items.Clear();
            foreach (var item in items)
            {
                if (item is not null)
                {
                    _ = listBox.Items.Add(item);
                }
            }
        }
        finally
        {
            listBox.EndUpdate();
        }

        //	Java's JList.setListData replaces the model and fires the "model" property change.
        foreach (var listener in m_propertyChangeListeners)
        {
            listener(new PropertyChangeEvent(listBox, "model", null, listBox.Items));
        }
    }

    /// <summary>
    /// Sets the popup's list height for a number of visible rows (Java <c>listBox.setVisibleRowCount</c>): the list box is
    /// sized to <paramref name="rows"/> item heights and the tool-strip host follows it.
    /// </summary>
    /// <param name="rows">the number of rows.</param>
    private void SetVisibleRowCount(int rows)
    {
        var itemHeight = GetItemHeight();
        var height = Math.Max(itemHeight, itemHeight * Math.Max(0, rows));
        var width = MeasurePopupWidth();
        listBox.Size = new Size(width, height);
        listHost.Size = new Size(width, height);
    }

    /// <summary>
    /// Applies Java's <c>popup.setMinimumSize(new Dimension(textBox.getWidth(), 10))</c>: the popup is at least as wide as
    /// the field (the list and its host are widened when they are narrower).
    /// </summary>
    /// <param name="minimumWidth">the minimum width.</param>
    private void SetPopupMinimumSize(int minimumWidth)
    {
        var width = Math.Max(minimumWidth, listBox.Width);
        listBox.Width = width;
        listHost.Width = width;
    }

    /// <summary>
    /// Makes an index visible by scrolling the list (Java <c>listBox.ensureIndexIsVisible</c>). A WinForms
    /// <see cref="ListBox"/> has no such member, so the top index is moved when the item is above or below the visible
    /// window.
    /// </summary>
    /// <param name="index">the index.</param>
    private void EnsureIndexIsVisible(int index)
    {
        if (index < 0 || index >= listBox.Items.Count)
        {
            return;
        }

        var visible = Math.Max(1, listBox.ClientSize.Height / GetItemHeight());
        if (index < listBox.TopIndex)
        {
            listBox.TopIndex = index;
        }
        else if (index >= listBox.TopIndex + visible)
        {
            listBox.TopIndex = Math.Max(0, index - visible + 1);
        }
    }

    /// <summary>The height of one list item, with a font-metric fallback before the list has a handle.</summary>
    /// <returns>the item height.</returns>
    private int GetItemHeight() => Math.Max(1, listBox.ItemHeight > 0 ? listBox.ItemHeight : listBox.Font.Height + 4);

    /// <summary>Measures the popup width from the widest item plus a vertical scrollbar (Java's list sized itself to its
    /// content).</summary>
    /// <returns>the width.</returns>
    private int MeasurePopupWidth()
    {
        var width = 0;
        for (var index = 0; index < listBox.Items.Count; index++)
        {
            var text = listBox.Items[index]?.ToString() ?? string.Empty;
            width = Math.Max(width, TextRenderer.MeasureText(text, listBox.Font).Width);
        }

        return width + SystemInformation.VerticalScrollBarWidth + 4;
    }

    /// <summary>Measures the width of the text before a caret position (the port's replacement for the Swing
    /// <c>modelToView</c> caret position).</summary>
    /// <param name="position">the caret position.</param>
    /// <returns>the pixel x of the caret.</returns>
    private int MeasureTextWidthBeforeCaret(int position)
    {
        var text = textBox.Text;
        var prefix = text[..Math.Clamp(position, 0, text.Length)];
        return TextRenderer.MeasureText(prefix, textBox.Font).Width;
    }

    /// <summary>Timer tick: shows the popup once (the Java non-repeating timer action).</summary>
    /// <param name="sender">the timer.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTimerTick(object? sender, EventArgs e)
    {
        _ = sender;
        timer.Stop();
        ShowPopup();
    }

    /// <summary>Maps the text field's keys to the Java keyboard actions (DOWN/UP/ESCAPE, and ENTER while the popup is up).
    /// </summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the key event.</param>
    private void OnTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        switch (e.KeyCode)
        {
            case Keys.Down:
                Show();
                e.SuppressKeyPress = true;
                break;

            case Keys.Up:
                Up();
                e.SuppressKeyPress = true;
                break;

            case Keys.Escape:
                HidePopupAction();
                e.SuppressKeyPress = true;
                break;

            case Keys.Enter when popup.Visible:
                Accept();
                e.SuppressKeyPress = true;
                break;
        }
    }

    /// <summary>Restarts the popup delay when the text changes (Java <c>DocumentListener</c>).</summary>
    /// <param name="sender">the text field.</param>
    /// <param name="e">the event arguments.</param>
    private void OnTextBoxTextChanged(object? sender, EventArgs e)
    {
        _ = sender;
        ShowPopupDelayed();
    }

    /// <summary>Forwards a click in the popup list to <see cref="MouseClicked"/> (Java
    /// <c>listBox.addMouseListener(this)</c>).</summary>
    /// <param name="sender">the list box.</param>
    /// <param name="e">the mouse event.</param>
    private void OnListBoxMouseClick(object? sender, MouseEventArgs e)
    {
        _ = sender;
        MouseClicked(e);
    }
}
