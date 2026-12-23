using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Popup auto-completion for a text field: as the user types, a filtered list pops up under the caret, which can be walked
/// with the arrow keys and accepted with ENTER. Port of <c>org.compiere.grid.ed.AutoCompleter</c> (290 Java lines, by
/// Santhosh Kumar T, with the timed triggering/refactoring of Teo Sarca and Cristina Ghita).
/// </summary>
/// <remarks>
/// <para>Java is an abstract helper that installs itself on a <c>JTextComponent</c>: a <c>JList</c> in a
/// <c>JPopupMenu</c>, a Swing <c>Timer</c> that delays the popup while the user types, document events for the text
/// changes, and keyboard actions for DOWN/UP/ESCAPE/ENTER. The port keeps that state machine on the ported controls:
/// the list is a <see cref="ListBox"/> hosted by a <see cref="ContextMenuStrip"/>, the delay is a
/// <see cref="System.Windows.Forms.Timer"/>, and the text changes come from the ported <see cref="CTextField"/>'s
/// <see cref="Control.TextChanged"/> event.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextComponent</c> → the ported <see cref="CTextField"/>. Java's constructor accepts the generic text component
/// and special-cases <c>JTextField</c> for the DOWN action; in the client the auto-completers are always installed on an
/// editable single-line field (the port's <c>CTextField</c>), so the port fixes the type at that class and applies the
/// field half unconditionally.</item>
/// <item><c>JList</c> → <see cref="ListBox"/>; <c>setVisibleRowCount(n)</c> has no WinForms counterpart, so the popup's list
/// height is computed from <c>n</c> item heights (<see cref="SetVisibleRowCount"/>); <c>ensureIndexIsVisible</c> →
/// <see cref="ListBox.TopIndex"/> arithmetic in <see cref="EnsureIndexIsVisible"/>; <c>getSelectedIndex</c>/
/// <c>setSelectedIndex</c>/<c>getSelectedValue</c>/<c>setListData</c>/<c>getModel().getSize()</c>/
/// <c>getModel().getElementAt(i)</c> → <see cref="ListBox.SelectedIndex"/>/<see cref="ListBox.SelectedItem"/>/
/// <see cref="ListBox.Items"/> (its <c>Count</c> and indexer). <c>setRequestFocusEnabled(false)</c>/<c>setFocusable(false)</c>
/// → <see cref="Control.TabStop"/> off (a WinForms list is still reachable by click, which is what the Java list wanted the
/// mouse listener for).</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; the Java scroll-pane wrapper around the list becomes a
/// <see cref="ToolStripControlHost"/> hosting the list box (a tool strip hosts one control, so no scroll pane is needed —
/// the list box scrolls itself). <c>setBorder(createLineBorder(black))</c> has no tool-strip counterpart (the strip paints
/// its own border); <c>setVisible(false)</c> → <see cref="ToolStripDropDown.Close()"/>;
/// <c>show(Component, x, y)</c> → <see cref="ContextMenuStrip.Show(Control, Point)"/>.</item>
/// <item><c>registerKeyboardAction(action, KeyStroke, WHEN_FOCUSED)</c> → the field's <see cref="Control.KeyDown"/> handler:
/// the ported <see cref="CTextField"/> declares key callbacks but is not a Swing input map, so the keys are matched and
/// suppressed in one handler. The Java ENTER action was registered while the popup was visible and unregistered by the
/// <c>PopupMenuListener.popupMenuWillBecomeInvisible</c> callback; the port tests
/// <see cref="ToolStripDropDown.Visible"/> in the same handler, and the two empty Java callbacks
/// (<c>popupMenuWillBecomeVisible</c>/<c>popupMenuCanceled</c>) have nothing to port.</item>
/// <item><c>DocumentListener</c> (<c>insertUpdate</c>/<c>removeUpdate</c>/<c>changedUpdate</c>) →
/// <see cref="Control.TextChanged"/> calling <see cref="ShowPopupDelayed"/>; the Java <c>changedUpdate</c> body was empty.
/// </item>
/// <item><c>Timer(PopupDelayMillis, ActionListener)</c> with <c>setRepeats(false)</c> → a
/// <see cref="System.Windows.Forms.Timer"/> whose tick stops itself after showing the popup once.</item>
/// <item><c>AbstractAction</c>s (<c>acceptAction</c>/<c>showAction</c>/<c>upAction</c>/<c>hidePopupAction</c>) → the private
/// methods <see cref="Accept"/>/<see cref="Show"/>/<see cref="Up"/>/<see cref="HidePopupAction"/>; their
/// <c>getClientProperty(AUTOCOMPLETER)</c> lookup becomes the field reference the instance already holds.</item>
/// <item><c>putClientProperty(AUTOCOMPLETER, this)</c> → <see cref="ClientProperties"/> under the same key, so the Java
/// property contract survives.</item>
/// <item><c>textBox.getUI().modelToView(textBox, pos).x</c> (the caret's pixel x) has no counterpart on a WinForms
/// <see cref="TextBox"/>; the port measures the text before the caret with
/// <see cref="TextRenderer.MeasureText(IDeviceContext,string,Font)"/> and uses that width — the documented approximation.
/// <c>BadLocationException</c> cannot occur with the clamped position, so Java's catch block has no port counterpart.
/// </item>
/// <item><c>textBox.getCaret().getDot()</c>/<c>getMark()</c> → <see cref="TextBoxBase.SelectionStart"/> (the minimum of the
/// two, which is what Java's <c>Math.min</c> selected).</item>
/// <item><c>MouseListener</c>: Java's abstract class declares the interface without implementing it, so each concrete
/// completer supplies <c>mouseClicked</c> etc. The port declares the five members abstract with the same signatures; the
/// list box's <see cref="Control.MouseClick"/> calls <see cref="MouseClicked"/> (Java's <c>listBox.addMouseListener(this)</c>).
/// </item>
/// <item><c>Util.stripDiacritics</c> is the ported <see cref="Compiere.Util.Util.StripDiacritics"/> (an identity port of
/// Java 5 behaviour); <c>String.toUpperCase</c> → <see cref="string.ToUpperInvariant"/>, <c>startsWith</c> →
/// <see cref="string.StartsWith(string, StringComparison)"/> with <see cref="StringComparison.Ordinal"/>.</item>
/// </list>
/// </remarks>
public abstract class AutoCompleter
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -5135462631871597277L;

    /// <summary>Client-property key under which the completer registers itself on the field (Java <c>AUTOCOMPLETER</c>).</summary>
    private const string AUTOCOMPLETER = "AUTOCOMPLETER";

    /// <summary>Delay before the popup is shown (Java <c>PopupDelayMillis</c>).</summary>
    private const int PopupDelayMillis = 500;

    /// <summary>Logger (Java <c>log = CLogger.getCLogger(getClass())</c>).</summary>
    protected readonly CLogger log;

    /// <summary>The popup's list (Java <c>listBox</c>, package-private in Java so the subclasses configure it).</summary>
    protected readonly ListBox listBox = new();

    /// <summary>The field the completer is installed on (Java <c>textBox</c>, package-private).</summary>
    protected readonly CTextField textBox;

    /// <summary>The popup menu (Java <c>popup</c>).</summary>
    private readonly ContextMenuStrip popup = new();

    /// <summary>The host that puts the list box into the popup (the port's counterpart of the Java scroll pane).</summary>
    private readonly ToolStripControlHost listHost;

    /// <summary>Whether the popup is empty (Java <c>m_empty</c>).</summary>
    private bool m_empty;

    /// <summary>The popup delay timer (Java <c>timer</c>).</summary>
    private readonly System.Windows.Forms.Timer timer;

    /// <summary>
    /// Creates the completer for a text field (Java <c>AutoCompleter(JTextComponent)</c>). Java's constructor is
    /// <c>public</c> although the class is abstract; the port declares it <see langword="protected"/> because only a derived
    /// class can construct it.
    /// </summary>
    /// <param name="comp">the field to complete.</param>
    protected AutoCompleter(CTextField comp)
    {
        log = CLogger.GetCLogger(GetType());
        textBox = comp;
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

        //	Java: new Timer(PopupDelayMillis, ...) with setRepeats(false).
        timer = new System.Windows.Forms.Timer { Interval = PopupDelayMillis };
        timer.Tick += OnTimerTick;

        //	Java: registerKeyboardAction(..., WHEN_FOCUSED) on the text component, and (for a JTextField) the
        //	document listener and the DOWN action. The ported CTextField is always the single-line text component.
        textBox.KeyDown += OnTextBoxKeyDown;
        textBox.TextChanged += OnTextBoxTextChanged;
    }

    /// <summary>Whether the popup is empty (Java <c>isEmpty</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsEmpty() => m_empty;

    /// <summary>Sets the empty flag (Java <c>setEmpty</c>).</summary>
    /// <param name="empty">the flag.</param>
    public void SetEmpty(bool empty) => m_empty = empty;

    /// <summary>
    /// Selects the next item in the list; it will not change the selection when the last item is already selected (Java
    /// <c>selectNextPossibleValue</c>).
    /// </summary>
    protected void SelectNextPossibleValue()
    {
        var si = listBox.SelectedIndex;
        if (si < listBox.Items.Count - 1)
        {
            listBox.SelectedIndex = si + 1;
            EnsureIndexIsVisible(si + 1);
        }
    }

    /// <summary>
    /// Selects the previous item in the list; it will not change the selection when the first item is already selected (Java
    /// <c>selectPreviousPossibleValue</c>).
    /// </summary>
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
    /// <remarks>Java dereferences both arguments (a <see langword="null"/> is a <c>NullPointerException</c>); the port throws
    /// <see cref="ArgumentNullException"/> at the same point.</remarks>
    protected static bool StartsWithIgnoreCase(string? str1, string? str2)
    {
        ArgumentNullException.ThrowIfNull(str1);
        ArgumentNullException.ThrowIfNull(str2);

        var s1 = (Compiere.Util.Util.StripDiacritics(str1.ToUpperInvariant()) ?? string.Empty).Trim();
        var s2 = (Compiere.Util.Util.StripDiacritics(str2.ToUpperInvariant()) ?? string.Empty).Trim();
        return s1.StartsWith(s2, StringComparison.Ordinal);
    }

    /// <summary>
    /// Updates the list model from the text field's content (Java <c>updateListData</c>).
    /// </summary>
    /// <returns>whether the popup should be shown.</returns>
    protected abstract bool UpdateListData();

    /// <summary>
    /// Called when the user has selected an item in the list; the implementation updates the text field (Java
    /// <c>acceptedListItem</c>).
    /// </summary>
    /// <param name="selected">the selected item.</param>
    protected abstract void AcceptedListItem(object? selected);

    /// <summary>Handles a click in the popup list (Java <c>mouseClicked</c>, supplied by the concrete completer).</summary>
    /// <param name="e">the mouse event.</param>
    public abstract void MouseClicked(MouseEventArgs e);

    /// <summary>Handles the mouse entering the popup list (Java <c>mouseEntered</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public abstract void MouseEntered(MouseEventArgs e);

    /// <summary>Handles the mouse leaving the popup list (Java <c>mouseExited</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public abstract void MouseExited(MouseEventArgs e);

    /// <summary>Handles a mouse button press in the popup list (Java <c>mousePressed</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public abstract void MousePressed(MouseEventArgs e);

    /// <summary>Handles a mouse button release in the popup list (Java <c>mouseReleased</c>).</summary>
    /// <param name="e">the mouse event.</param>
    public abstract void MouseReleased(MouseEventArgs e);

    /// <summary>Restarts the popup delay timer (Java <c>showPopupDelayed</c>).</summary>
    private void ShowPopupDelayed()
    {
        log.Finest("showPopupDelayed..");
        //	Java: timer.setRepeats(false); timer.start(); — the tick stops the timer itself.
        timer.Stop();
        timer.Start();
    }

    /// <summary>Shows the popup with the current list data, or hides it when there is nothing to show (Java <c>showPopup</c>).</summary>
    private void ShowPopup()
    {
        log.Finest("showPopup");
        popup.Close();
        if (textBox.Enabled && UpdateListData() && listBox.Items.Count != 0)
        {
            SetEmpty(false);
            var size = listBox.Items.Count;
            SetVisibleRowCount(size < 10 ? size : 10);

            //	Java: int pos = min(caret.getDot(), caret.getMark()); x = getUI().modelToView(textBox, pos).x.
            var pos = Math.Min(textBox.SelectionStart, textBox.SelectionStart + textBox.SelectionLength);
            var x = MeasureTextWidthBeforeCaret(pos);
            popup.Show(textBox, new Point(x, textBox.Height));
        }
        else
        {
            popup.Close();
            SetEmpty(true);
        }

        _ = textBox.Focus();
    }

    /// <summary>Accepts the selected (or first matching) list item and hides the popup (Java <c>acceptAction</c>).</summary>
    private void Accept()
    {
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
        if (!textBox.Enabled)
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
        if (!textBox.Enabled)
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
        if (textBox.Enabled)
        {
            popup.Close();
        }
    }

    /// <summary>
    /// Sets the popup height for a number of visible rows (Java <c>listBox.setVisibleRowCount</c>): the list box is sized to
    /// <paramref name="rows"/> item heights and the tool-strip host follows it.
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

    /// <summary>
    /// Measures the popup width from the widest item plus a vertical scrollbar (Java's list sized itself to its content).
    /// </summary>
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

    /// <summary>
    /// Measures the width of the text before the caret (the port's replacement for the Swing
    /// <c>modelToView</c> caret position).
    /// </summary>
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
        timer.Stop();
        ShowPopup();
    }

    /// <summary>Maps the text field's keys to the Java keyboard actions (DOWN/UP/ESCAPE, and ENTER while the popup is up).</summary>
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

    /// <summary>Forwards a click in the popup list to the concrete completer (Java <c>listBox.addMouseListener(this)</c>).</summary>
    /// <param name="sender">the list box.</param>
    /// <param name="e">the mouse event.</param>
    private void OnListBoxMouseClick(object? sender, MouseEventArgs e)
    {
        _ = sender;
        MouseClicked(e);
    }
}
