using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere coloured combo box with auto-reduction: an editable combo whose popup list is filtered as the user types.
/// Port of <c>org.compiere.swing.CComboBox</c>.
/// </summary>
/// <remarks>
/// <para>The Java class wraps the Swing model in a <c>ReducibleModel</c> view adapter (a <c>MutableComboBoxModel</c> that
/// also implements <c>ListDataListener</c>) and drives it from a key listener on the editor component. WinForms combo
/// boxes are not model/view, so the port keeps the same three data sets and the same algorithm â€” the wrapped model
/// (<c>m_model</c>, Java <c>ReducibleModel.m_model</c>), the snapshot of it (<c>m_modelData</c>) and the visible/filtered
/// data (<c>m_visibleData</c>) that is actually bound to <see cref="ComboBox.Items"/> â€” and refilters on
/// <see cref="ComboBox.TextUpdate"/> instead of the Swing input map.</para>
/// <para>Because the Java adapter is an inner class, its whole member surface (the <c>ListDataListener</c> callbacks, the
/// <c>ListModel</c>/<c>ComboBoxModel</c> accessors and the mutators) is declared on the control itself in the port: the
/// Swing model interface has no .NET counterpart, and flattening it keeps the Java method names â€” and with them the
/// filtering pipeline â€” callable from the ported classes.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComboBox</c> â†’ <see cref="ComboBox"/> with <see cref="ComboBoxStyle.DropDown"/> (editable, as Java's
/// <c>setEditable(true)</c>); <c>getSelectedItem</c>/<c>setSelectedItem</c> â†’
/// <see cref="ComboBox.SelectedItem"/>/<see cref="ListControl.SelectedItem"/>.</item>
/// <item><c>ComboBoxModel</c>/<c>MutableComboBoxModel</c>/<c>DefaultComboBoxModel</c> have no counterpart: the port keeps
/// the wrapped model as an <see cref="IList{T}"/> of items (<see cref="SetModel(IList{object?})"/>), which is what the
/// Swing model provided. The Java mutability check (<c>checkMutableComboBoxModel</c>) is not needed: the port's model is
/// always mutable.</item>
/// <item><c>EventListenerList</c>/<c>ListDataListener</c>/<c>ListDataEvent</c> â†’ the nested <see cref="ListDataListener"/>
/// interface with <see cref="ListDataEventArgs"/>, registered through the Java-named
/// <see cref="AddListDataListener"/>/<see cref="RemoveListDataListener"/> and notified by
/// <see cref="FireContentsChanged"/>. A typed .NET interface is used instead of a bean event because the Java listener has
/// three callbacks with different meanings (<c>contentsChanged</c>/<c>intervalAdded</c>/<c>intervalRemoved</c>); the
/// single-payload .NET form carries the kind in <see cref="ListDataEventArgs.Type"/>.</item>
/// <item>The anonymous Swing listeners become named members wired as .NET events: the focus listener â†’
/// <see cref="FocusGained"/>/<see cref="FocusLost"/> on <see cref="Control.GotFocus"/>/<see cref="Control.LostFocus"/>;
/// the two mouse listeners â†’ <see cref="MousePressed"/>/<see cref="MouseClicked"/>; the key listener â†’
/// <see cref="KeyPressed"/> on <see cref="Control.KeyDown"/>; the two <c>Runnable</c>s â†’ <see cref="Run"/> and
/// <see cref="UpdatePopupMenu"/>, both invoked deferred with <see cref="Control.BeginInvoke(Delegate)"/> where the Java
/// code used <c>SwingUtilities.invokeLater</c>.</item>
/// <item>Java's filter is applied from a deferred task queued by <c>keyPressed</c>; the port applies it from
/// <see cref="ComboBox.TextUpdate"/>, which fires after the keystroke has updated the editor, so no deferral is needed
/// and pasted text is filtered too (a documented improvement). <see cref="Run"/> stays the entry point of that
/// filter step.</item>
/// <item><c>setIcon</c> stores the icon (WinForms has no drop-down arrow-button icon to set); <c>setUI</c> and the
/// <c>CompiereComboBoxUI</c>/<c>AdempiereComboBoxUI</c> arrow-button mouse forwarding are omitted â€” the port installs no
/// UI delegates, so there is no arrow button to forward events to. <see cref="AddMouseListener"/> therefore forwards the
/// supplied handler to the combo's own .NET mouse events (see its remarks).</item>
/// <item><c>getClientProperty(AUTO_REDUCIBLE_PROPERTY)</c> â†’ <see cref="ClientProperties"/>, so the two flags keep their
/// Java keys and behaviour.</item>
/// <item><c>FocusManager.upFocusCycle()</c> on ESC â†’ <see cref="Container.SelectNextControl"/> on the parent.</item>
/// <item><c>setBackground(Color)</c> â†’ the <see cref="Control.BackColor"/> override; WinForms uses that colour for the
/// drop-down list and the edit area. <c>getEditor().getEditorComponent()</c> has no counterpart: the combo box's own
/// edit area is the editor, so the focus/mouse handlers attach to the control.</item>
/// <item><c>SwingUtilities.isLeftMouseButton</c> â†’ <see cref="MouseEventArgs.Button"/> is
/// <see cref="MouseButtons.Left"/>; <c>isPopupVisible</c>/<c>showPopup</c>/<c>hidePopup</c> â†’
/// <see cref="ComboBox.DroppedDown"/>.</item>
/// </list>
/// </remarks>
public class CComboBox : ComboBox, CEditor
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 5918151626085721856L;

    /// <summary>Field height captured at construction (Java <c>FIELD_HIGHT</c>).</summary>
    public static int FIELD_HIGHT;

    /// <summary>Property key for auto-reduction (Java <c>AUTO_REDUCIBLE_PROPERTY</c>).</summary>
    public const string AUTO_REDUCIBLE_PROPERTY = "autoReducible";

    /// <summary>Property key for case-sensitive auto-reduction (Java <c>CASE_SENSITIVE_PROPERTY</c>).</summary>
    public const string CASE_SENSITIVE_PROPERTY = "caseSensitive";

    /// <summary>The wrapped model â€” every element, whether currently visible or not (Java <c>ReducibleModel.m_model</c>).</summary>
    private readonly List<object?> m_model = new();

    /// <summary>The snapshot of the wrapped model the visible data is rebuilt from (Java <c>ReducibleModel.m_modelData</c>).</summary>
    private readonly List<object?> m_modelData = new();

    /// <summary>The visible data â€” what is bound to the list after filtering (Java <c>m_visibleData</c>).</summary>
    private readonly List<object?> m_visibleData = new();

    /// <summary>The registered model listeners (Java <c>EventListenerList</c>).</summary>
    private readonly List<ListDataListener> m_listDataListeners = new();

    /// <summary>The current filter text (Java <c>m_filter</c>).</summary>
    private string m_filter = string.Empty;

    /// <summary>The cached lower-case filter (Java <c>m_lcFilter</c>).</summary>
    private string m_lcFilter = string.Empty;

    /// <summary>The icon (Java <c>m_icon</c>; stored only, see the class remarks).</summary>
    private Image? m_icon;

    /// <summary>Whether a value is required (Java <c>m_mandatory</c>).</summary>
    private bool m_mandatory;

    /// <summary>Guards re-entrancy while the visible list is rebuilt.</summary>
    private bool m_updating;

    /// <summary>The installed look-and-feel (Java's <c>ui</c> field, kept for the same installation step).</summary>
    private Compiere.Plaf.CompiereComboBoxUI? m_ui;

    /// <summary>The ported arrow-button overlay (Java's <c>MetalComboBoxButton</c> has no WinForms counterpart).</summary>
    private ComboArrowOverlay? m_arrow;

    /// <summary>Places the arrow overlay over the native drop-down button.</summary>
    private void PositionArrowOverlay()
    {
        if (m_arrow is null || !IsHandleCreated || Parent is null || !Visible)
        {
            if (m_arrow is not null && m_arrow.Parent is not null)
            {
                m_arrow.Visible = false;
            }

            return;
        }

        if (m_arrow.Parent != Parent)
        {
            m_arrow.Parent?.Controls.Remove(m_arrow);
            Parent.Controls.Add(m_arrow);
        }

        var width = SystemInformation.VerticalScrollBarWidth + 2;
        //	The combo's bounds are relative to the parent; the overlay covers the right edge of the combo.
        m_arrow.Bounds = new Rectangle(Math.Max(0, Right - width - 1), Top + 1, width, Math.Max(0, Height - 2));
        m_arrow.Visible = true;
        m_arrow.BringToFront();
    }

    /// <summary>
    /// Port-only overlay that paints the Java combo arrow (the shared <see cref="Compiere.Plaf.CompiereWidgetPainter.PaintComboArrow"/>)
    /// over the native drop-down button and opens the drop-down when clicked.
    /// </summary>
    private sealed class ComboArrowOverlay : Control
    {
        private readonly CComboBox m_owner;

        public ComboArrowOverlay(CComboBox owner)
        {
            m_owner = owner;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer,
                true);
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);
            var painter = new WinFormsPainter(e.Graphics);
            Compiere.Plaf.CompiereWidgetPainter.PaintComboArrow(painter, ClientRectangle,
                pressed: m_owner.DroppedDown, enabled: m_owner.Enabled);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                m_owner.Focus();
                m_owner.DroppedDown = true;
            }
        }
    }

    /// <summary>Creates an empty combo box (Java <c>CComboBox()</c>).</summary>
    public CComboBox()
    {
        Init();
    }

    /// <summary>Creates a combo box from model items (Java <c>CComboBox(ComboBoxModel)</c>).</summary>
    /// <param name="model">the model items.</param>
    public CComboBox(IList<object?>? model)
        : this()
    {
        if (model is not null)
        {
            SetModel(model);
        }
    }

    /// <summary>Creates a combo box from an item array (Java <c>CComboBox(Object[])</c>).</summary>
    /// <param name="items">the items.</param>
    public CComboBox(object?[]? items)
        : this()
    {
        if (items is not null)
        {
            SetModel(items);
        }
    }

    /// <summary>
    /// Creates a combo box from an item array and selects the entry whose ID equals <paramref name="key"/> (Java
    /// <c>CComboBox(Object[], String)</c>). Java's loop condition is <c>i &lt; 0</c>, so it never runs and the key is
    /// effectively ignored; the port keeps that behaviour.
    /// </summary>
    /// <param name="items">the items.</param>
    /// <param name="key">the key, ignored as in Java.</param>
    public CComboBox(object?[]? items, string? key)
        : this(items)
    {
        _ = key;
    }

    /// <summary>Common init (Java <c>init</c>): editable, auto-reducible, focus/mouse/key behaviour.</summary>
    private void Init()
    {
        UIManager.ApplyControlDefaults(this);
        //	Java's combo box is installed by the look-and-feel (CompiereComboBoxUI.installUI creates the popup); WinForms
        //	creates its native dropdown itself, so the port keeps the Java UI object for the same install step.
        m_ui = Compiere.Plaf.CompiereComboBoxUI.CreateUI(this);
        m_ui.InstallUI(this);
        DropDownStyle = ComboBoxStyle.DropDown;
        //	Java's Metal combo box paints its own arrow button and border; WinForms' default style draws the modern
        //	visual-style part, so the flat style lets the theme colours of the control show (as the Metal UI does).
        FlatStyle = FlatStyle.Flat;
        //	Field colours from the theme: the edit area and the drop-down list both use it (WinForms paints the list with the
        //	control's BackColor), so a combo matches the other editors instead of the default Window colour.
        BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Normal();
        FIELD_HIGHT = Height;

        //	Java's Metal combo paints the arrow button itself (MetalComboBoxButton). WinForms paints the native drop-down
        //	button, so a small overlay covers it with the shared CompiereWidgetPainter.PaintComboArrow and forwards the click to
        //	the native drop-down, which keeps the editing behaviour untouched.
        m_arrow = new ComboArrowOverlay(this);
        //	A native ComboBox does not display child controls reliably, so the overlay is hosted by the combo's parent and
        //	positioned over the combo's right edge (the parent is known only after the combo is added to the form).
        ParentChanged += (_, _) => PositionArrowOverlay();
        Resize += (_, _) => PositionArrowOverlay();
        Move += (_, _) => PositionArrowOverlay();
        HandleCreated += (_, _) => PositionArrowOverlay();
        VisibleChanged += (_, _) => PositionArrowOverlay();
        DropDown += (_, _) => m_arrow.Invalidate();
        DropDownClosed += (_, _) => m_arrow.Invalidate();

        SetAutoReducible(true);

        //	When auto-reducing, the focus handling ensures all choices are shown on entry and a valid selection is in place
        //	on exit (Java's FocusListener on the editor component).
        GotFocus += (_, _) => FocusGained();
        LostFocus += (_, _) => FocusLost();

        //	Typing filters (Java's key listener on the editor component; TextUpdate is the post-keystroke state).
        TextUpdate += (_, _) =>
        {
            if (IsAutoReducible() && !m_updating)
            {
                Run();
            }
        };

        //	The Swing key listener (Java's ReducibleKeyListener).
        KeyDown += (_, e) => KeyPressed(e);

        //	The two anonymous Swing mouse listeners.
        MouseDown += (_, e) => MousePressed(e);
        MouseClick += (_, e) => MouseClicked(e);
    }

    /// <summary>Whether the combo box is editable (Java <c>isEditable</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsEditable() => DropDownStyle != ComboBoxStyle.DropDownList;

    /// <summary>Sets editability (Java <c>setEditable</c>).</summary>
    /// <param name="editable">the flag.</param>
    public void SetEditable(bool editable)
        => DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList;

    /// <summary>The wrapped model (Java <c>getCompleteComboBoxModel</c>, i.e. the model behind the filter).</summary>
    /// <returns>a copy of the full item list.</returns>
    public IList<object?> GetCompleteComboBoxModel() => m_model.ToList();

    /// <summary>Sets the wrapped model (Java <c>setModel(ComboBoxModel)</c>).</summary>
    /// <param name="model">the model items.</param>
    public void SetModel(IList<object?> model)
    {
        ArgumentNullException.ThrowIfNull(model);

        m_model.Clear();
        m_model.AddRange(model);
        m_filter = string.Empty;
        m_lcFilter = string.Empty;
        UpdateDataModel();
        UpdateModel(false);

        //	Java's JComboBox.setModel selects the model's first element.
        if (m_visibleData.Count > 0)
        {
            SelectedIndex = 0;
        }
    }

    /// <summary>Sets the wrapped model from an array (Java's <c>Object[]</c> constructor path).</summary>
    /// <param name="items">the items.</param>
    public void SetModel(object?[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        SetModel(new List<object?>(items));
    }

    /// <summary>The wrapped model the combo box shows (Java <c>ReducibleModel.getModel</c>).</summary>
    /// <returns>the live model list.</returns>
    /// <remarks>
    /// Java's wrapped model fired <c>ListDataListener</c> events, so a direct mutation refreshed the snapshot
    /// automatically. The port's list has no events: after changing the returned list directly, call
    /// <see cref="UpdateDataModel"/> and <see cref="UpdateModel"/> (or use <see cref="AddElement"/>/
    /// <see cref="RemoveElement"/>, which do it) to refresh the visible data.
    /// </remarks>
    public IList<object?> GetModel() => m_model;

    /// <summary>Adds a model element (Java <c>ReducibleModel.addElement</c>).</summary>
    /// <param name="anObject">the element.</param>
    public void AddElement(object? anObject)
    {
        m_model.Add(anObject);
        m_modelData.Add(anObject);
        UpdateModel(false);
    }

    /// <summary>Inserts a model element (Java <c>ReducibleModel.insertElementAt</c>).</summary>
    /// <param name="anObject">the element.</param>
    /// <param name="index">the index.</param>
    public void InsertElementAt(object? anObject, int index)
    {
        var target = Math.Clamp(index, 0, m_model.Count);
        m_model.Insert(target, anObject);
        m_modelData.Insert(Math.Clamp(index, 0, m_modelData.Count), anObject);
        UpdateModel(false);
    }

    /// <summary>Removes a model element (Java <c>ReducibleModel.removeElement</c>).</summary>
    /// <param name="anObject">the element.</param>
    public void RemoveElement(object? anObject)
    {
        _ = m_model.Remove(anObject);
        _ = m_modelData.Remove(anObject);
        m_visibleData.Clear();
        UpdateModel(false);
    }

    /// <summary>Removes a model element at an index (Java <c>ReducibleModel.removeElementAt</c>).</summary>
    /// <param name="index">the index.</param>
    public void RemoveElementAt(int index)
    {
        if (index >= 0 && index < m_model.Count)
        {
            m_model.RemoveAt(index);
        }

        if (index >= 0 && index < m_modelData.Count)
        {
            m_modelData.RemoveAt(index);
        }

        m_visibleData.Clear();
        UpdateModel(false);
    }

    /// <summary>Removes all model elements (Java <c>ReducibleModel.removeAllElements</c>).</summary>
    public void RemoveAllElements()
    {
        m_model.Clear();
        m_modelData.Clear();
        m_visibleData.Clear();
        UpdateModel(false);
    }

    /// <summary>Removes all model elements (Java <c>removeAllItems</c>).</summary>
    public void RemoveAllItems() => RemoveAllElements();

    /// <summary>The item count of the visible list (Java <c>getItemCount</c> / <c>ReducibleModel.getSize</c>).</summary>
    /// <returns>the count.</returns>
    public int GetItemCount() => GetSize();

    /// <summary>The size of the visible (filtered) list (Java <c>ListModel.getSize</c>).</summary>
    /// <returns>the count.</returns>
    public int GetSize() => m_visibleData.Count;

    /// <summary>Returns the visible item at an index (Java <c>ListModel.getElementAt</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the item.</returns>
    public object? GetElementAt(int index) => m_visibleData[index];

    /// <summary>Returns the visible item at an index (Java <c>getItemAt</c>).</summary>
    /// <param name="index">the index.</param>
    /// <returns>the item, or <see langword="null"/>.</returns>
    public object? GetItemAt(int index) => index >= 0 && index < m_visibleData.Count ? m_visibleData[index] : null;

    /// <summary>
    /// Sets the icon of the arrow button (Java <c>setIcon</c>). WinForms has no drop-down arrow-button icon, so the port
    /// stores it.
    /// </summary>
    /// <param name="defaultIcon">the icon.</param>
    public void SetIcon(Image? defaultIcon) => m_icon = defaultIcon;

    /// <summary>The stored arrow-button icon (Java <c>m_icon</c>).</summary>
    /// <returns>the icon.</returns>
    public Image? GetIconValue() => m_icon;

    /// <summary>
    /// Whether the popup should be displayed (Java <c>displayPopup</c>; called by the combo UI). The port returns the same
    /// answer and lets WinForms show the list.
    /// </summary>
    /// <returns><see langword="true"/>.</returns>
    public bool DisplayPopup() => true;

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">the flag.</param>
    public void SetMandatory(bool mandatory)
    {
        m_mandatory = mandatory;
        SetBackground(false);
    }

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsMandatory() => m_mandatory;

    /// <summary>Enables or disables the combo box (Java <c>setReadWrite</c>).</summary>
    /// <param name="readWrite">the flag.</param>
    public void SetReadWrite(bool readWrite)
    {
        if (Enabled != readWrite)
        {
            Enabled = readWrite;
        }

        SetBackground(false);
    }

    /// <summary>Whether the combo box is enabled (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => Enabled;

    /// <summary>Sets the background by edit/mandatory/error state (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">the error state.</param>
    public void SetBackground(bool error)
    {
        if (error)
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Error();
        }
        else if (!IsReadWrite())
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive();
        }
        else if (m_mandatory)
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Mandatory();
        }
        else
        {
            BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        }
    }

    /// <summary>The background colour (Java <c>setBackground(Color)</c> ignores an unchanged value).</summary>
    public override Color BackColor
    {
        get => base.BackColor;
        set
        {
            if (value.Equals(base.BackColor))
            {
                return;
            }

            base.BackColor = value;
        }
    }

    /// <summary>Sets the value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    public void SetValue(object? value) => SetSelectedItem(value);

    /// <summary>The value (Java <c>getValue</c>).</summary>
    /// <returns>the selected item.</returns>
    public object? GetValue() => SelectedItem;

    /// <summary>The display value (Java <c>getDisplay</c>); empty for <see langword="null"/>.</summary>
    /// <returns>the text.</returns>
    public string GetDisplay() => SelectedItem?.ToString() ?? string.Empty;

    /// <summary>Sets the selected item (Java <c>ReducibleModel.setSelectedItem</c>: only a model element or null).</summary>
    /// <param name="anObject">the item.</param>
    public void SetSelectedItem(object? anObject)
    {
        if (anObject is null || m_modelData.Contains(anObject))
        {
            SelectedItem = anObject;
        }
    }

    /// <summary>Sets the action command; defaults the name to it (Java <c>setActionCommand</c>).</summary>
    /// <param name="actionCommand">the command.</param>
    /// <remarks>
    /// <see cref="ComboBox"/> has no action-command property (that is Swing's <c>ActionEvent</c> payload), so the port
    /// stores it in <see cref="ClientProperties"/> under the Java name and still defaults the control name from it.
    /// </remarks>
    public void SetActionCommand(string? actionCommand)
    {
        ClientProperties.Put(this, ActionCommandKey, actionCommand ?? string.Empty);
        if (string.IsNullOrEmpty(Name) && !string.IsNullOrEmpty(actionCommand))
        {
            Name = actionCommand;
        }
    }

    /// <summary>The stored action command (Java <c>getActionCommand</c>).</summary>
    /// <returns>the command.</returns>
    public string GetActionCommand() => ClientProperties.Get(this, ActionCommandKey) as string ?? string.Empty;

    private const string ActionCommandKey = "ActionCommand";

    /// <summary>
    /// Whether an element passes the current filter (Java <c>isMatchingFilter</c>): a case-insensitive (unless
    /// <see cref="IsCaseSensitive"/>) substring search on the element's text.
    /// </summary>
    /// <param name="element">the element.</param>
    /// <returns>the flag.</returns>
    protected virtual bool IsMatchingFilter(object? element)
    {
        var str = element?.ToString()?.Trim() ?? string.Empty;
        if (!IsCaseSensitive())
        {
            str = str.ToLowerInvariant();
        }

        return str.IndexOf(GetMatchingFilter(), StringComparison.Ordinal) > -1;
    }

    /// <summary>The filter used for matching, honouring case sensitivity (Java <c>getMatchingFilter</c>).</summary>
    /// <returns>the filter.</returns>
    private string GetMatchingFilter() => IsCaseSensitive() ? m_filter : m_lcFilter;

    /// <summary>The current filter text (Java <c>ReducibleModel.getFilter</c>).</summary>
    /// <returns>the filter.</returns>
    public string GetFilter() => m_filter;

    /// <summary>
    /// Sets the current filter text without rebuilding the list (Java <c>ReducibleModel.setFilter</c>). The lower-case
    /// cache is recomputed from the trimmed text, as Java does.
    /// </summary>
    /// <param name="filter">the filter text; <see langword="null"/> becomes the empty filter.</param>
    public void SetFilter(string? filter)
    {
        m_filter = filter ?? string.Empty;
        m_lcFilter = (filter ?? string.Empty).Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Re-reads the snapshot of the wrapped model (Java <c>ReducibleModel.updateDataModel</c>): the port's wrapped model is
    /// its own list, so this copies it into the <c>m_modelData</c> snapshot the visible list is rebuilt from.
    /// </summary>
    public void UpdateDataModel()
    {
        m_modelData.Clear();
        m_modelData.AddRange(m_model);
    }

    /// <summary>
    /// Rebuilds the visible list from the snapshot, optionally applying the current filter, re-binds
    /// <see cref="ComboBox.Items"/> and notifies the model listeners (Java <c>ReducibleModel.updateModel</c>).
    /// </summary>
    /// <param name="filtering">whether the filter should be applied.</param>
    public void UpdateModel(bool filtering)
    {
        var includeAll = !filtering || !IsAutoReducible() || m_lcFilter.Length == 0;
        if (includeAll)
        {
            m_visibleData.Clear();
            m_visibleData.AddRange(m_modelData);
        }
        else
        {
            m_visibleData.Clear();
            foreach (var element in m_modelData)
            {
                if (element is null || IsMatchingFilter(element))
                {
                    m_visibleData.Add(element);
                }
            }
        }

        BindVisibleItems();
        FireContentsChanged();
    }

    /// <summary>
    /// Binds the visible data to <see cref="ComboBox.Items"/>, keeping the previous selection when it is still visible (the
    /// WinForms replacement for Swing's model notification).
    /// </summary>
    private void BindVisibleItems()
    {
        m_updating = true;
        try
        {
            var selected = SelectedItem;
            Items.Clear();
            foreach (var item in m_visibleData)
            {
                //	Java allows null elements (a blank choice); WinForms' item collection does not, so a null element is
                //	shown as an empty string, which is what the list renders for it anyway.
                _ = Items.Add(item ?? string.Empty);
            }

            if (selected is not null && m_visibleData.Contains(selected))
            {
                SelectedItem = selected;
            }
        }
        finally
        {
            m_updating = false;
        }
    }

    /// <summary>Whether auto-reduction is on (Java <c>isAutoReducible</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsAutoReducible() => ClientProperties.Get(this, AUTO_REDUCIBLE_PROPERTY) is true;

    /// <summary>Sets auto-reduction (Java <c>setAutoReducible</c>).</summary>
    /// <param name="autoreducible">the flag.</param>
    public void SetAutoReducible(bool autoreducible)
    {
        if (IsAutoReducible() == autoreducible)
        {
            return;
        }

        ClientProperties.Put(this, AUTO_REDUCIBLE_PROPERTY, autoreducible);
        UpdateReducibleModel(false);
    }

    /// <summary>Whether auto-reduction is case sensitive (Java <c>isCaseSensitive</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsCaseSensitive() => ClientProperties.Get(this, CASE_SENSITIVE_PROPERTY) is true;

    /// <summary>Sets case-sensitive auto-reduction (Java <c>setCaseSensitive</c>).</summary>
    /// <param name="caseSensitive">the flag.</param>
    public void SetCaseSensitive(bool caseSensitive)
        => ClientProperties.Put(this, CASE_SENSITIVE_PROPERTY, caseSensitive);

    /// <summary>
    /// Rebuilds the visible list from the model, optionally applying the current filter (Java
    /// <c>updateReducibleModel</c>).
    /// </summary>
    /// <param name="filtering">whether the filter should be applied.</param>
    internal void UpdateReducibleModel(bool filtering)
    {
        if (!filtering && m_visibleData.Count == m_model.Count)
        {
            return;
        }

        if (filtering || m_visibleData.Count != m_model.Count)
        {
            if (Parent is not null)
            {
                DroppedDown = false;
            }

            //	Remember the caret position.
            var position = SelectionStart;

            //	Update the model.
            SetFilter(Text);
            UpdateModel(filtering);

            //	Reset the caret.
            m_updating = true;
            try
            {
                Text = GetFilter();
                SelectionStart = Math.Clamp(position, 0, Text.Length);
            }
            finally
            {
                m_updating = false;
            }

            //	Ensure the combo box is resized to match the popup, if necessary.
            if (Parent is not null)
            {
                Parent.PerformLayout();
                Parent.Invalidate();
                ShowPopupPreservingText();
            }
        }
    }

    /// <summary>
    /// Opens the popup while keeping the editor text the user typed. WinForms' <see cref="ComboBox.DroppedDown"/> selects
    /// the first item and rewrites <see cref="Control.Text"/> with it, whereas Swing's <c>showPopup</c> leaves the editor
    /// text alone; the port restores the typed text after opening (and keeps the caret) to preserve Java's filtering
    /// behaviour.
    /// </summary>
    private void ShowPopupPreservingText()
    {
        if (!Visible || GetSize() == 0 || DroppedDown)
        {
            return;
        }

        var text = Text;
        var caret = SelectionStart;
        DroppedDown = true;
        m_updating = true;
        try
        {
            Text = text;
            SelectionStart = Math.Clamp(caret, 0, Text.Length);
        }
        finally
        {
            m_updating = false;
        }
    }

    /// <summary>Registers a model listener, ignoring duplicate registrations as Java's <c>EventListenerList</c> did.</summary>
    /// <param name="listener">the listener.</param>
    public void AddListDataListener(ListDataListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        _ = m_listDataListeners.Remove(listener);
        m_listDataListeners.Add(listener);
    }

    /// <summary>Removes a model listener (Java <c>ListModel.removeListDataListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemoveListDataListener(ListDataListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        _ = m_listDataListeners.Remove(listener);
    }

    /// <summary>The registered model listeners (Java <c>getListDataListeners</c>).</summary>
    /// <returns>a snapshot array of the listeners.</returns>
    public ListDataListener[] GetListDataListeners() => m_listDataListeners.ToArray();

    /// <summary>
    /// Notifies the listeners that the visible data changed as a whole (Java <c>fireContentsChanged</c>).
    /// </summary>
    public void FireContentsChanged()
    {
        var listeners = GetListDataListeners();
        if (listeners.Length == 0)
        {
            return;
        }

        var args = new ListDataEventArgs(ListDataEventType.ContentsChanged, 0, GetSize());
        foreach (var listener in listeners)
        {
            listener.ContentsChanged(args);
        }
    }

    /// <summary>
    /// The wrapped model's <c>contentsChanged</c> notification (Java <c>ReducibleModel.contentsChanged</c>): re-reads the
    /// snapshot, rebuilds the visible list and refreshes the popup when it is open.
    /// </summary>
    /// <param name="e">the change event.</param>
    public void ContentsChanged(ListDataEventArgs e)
    {
        _ = e;
        UpdateDataModel();
        UpdateModel(false);
        if (DroppedDown)
        {
            //	Java: hidePopup(); showPopup(); â€” the port hides and reopens while keeping the typed text.
            DroppedDown = false;
            ShowPopupPreservingText();
        }
    }

    /// <summary>The wrapped model's <c>intervalAdded</c> notification (Java <c>ReducibleModel.intervalAdded</c>).</summary>
    /// <param name="e">the change event.</param>
    public void IntervalAdded(ListDataEventArgs e)
    {
        _ = e;
        UpdateDataModel();
        UpdateModel(false);
    }

    /// <summary>The wrapped model's <c>intervalRemoved</c> notification (Java <c>ReducibleModel.intervalRemoved</c>).</summary>
    /// <param name="e">the change event.</param>
    public void IntervalRemoved(ListDataEventArgs e)
    {
        _ = e;
        UpdateDataModel();
        UpdateModel(false);
    }

    /// <summary>
    /// Registers a Swing-style mouse listener (Java <c>addMouseListener</c>). WinForms has no arrow button to forward the
    /// handler to, so the handler is attached to the combo box's own press/release/click events; the drop-down button
    /// opens the list natively (see the class remarks).
    /// </summary>
    /// <param name="listener">the handler.</param>
    public void AddMouseListener(MouseEventHandler listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        MouseDown += listener;
        MouseUp += listener;
        MouseClick += listener;
    }

    /// <summary>Removes a listener added with <see cref="AddMouseListener"/> (Java <c>removeMouseListener</c>).</summary>
    /// <param name="listener">the handler.</param>
    public void RemoveMouseListener(MouseEventHandler listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        MouseDown -= listener;
        MouseUp -= listener;
        MouseClick -= listener;
    }

    /// <summary>The focus-gained behaviour of Java's anonymous <c>FocusListener</c>: select all and repaint.</summary>
    public void FocusGained()
    {
        if (IsEditable())
        {
            SelectAll();
        }

        Invalidate();
    }

    /// <summary>
    /// The focus-lost behaviour of Java's anonymous <c>FocusListener</c>: when auto-reducing, make sure a valid selection
    /// is in place; then reset the caret and hide the popup.
    /// </summary>
    public void FocusLost()
    {
        if (IsAutoReducible())
        {
            var item = SelectedItem;
            if (item is null && GetSize() != 0)
            {
                item = GetElementAt(0);
            }

            if (item is null)
            {
                UpdateReducibleModel(false);
                if (GetSize() != 0)
                {
                    item = GetElementAt(0);
                }
                else
                {
                    return;
                }
            }

            SetSelectedItem(item);
        }

        SelectionStart = 0;
        DroppedDown = false;
        Invalidate();
    }

    /// <summary>
    /// The combo box's mouse-pressed behaviour (Java's anonymous combo mouse listener): a left press of an auto-reducible
    /// combo rebuilds the reducible model.
    /// </summary>
    /// <param name="e">the mouse event.</param>
    public void MousePressed(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && IsAutoReducible())
        {
            UpdateReducibleModel(false);
        }
    }

    /// <summary>
    /// The editor mouse-click behaviour (Java's anonymous editor mouse listener): a left click of an auto-reducible combo
    /// rebuilds the reducible model and opens the popup when it is closed.
    /// </summary>
    /// <param name="e">the mouse event.</param>
    public void MouseClicked(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && IsAutoReducible() && !DroppedDown)
        {
            UpdateReducibleModel(false);
            ShowPopupPreservingText();
        }
    }

    /// <summary>
    /// The key behaviour of Java's <c>ReducibleKeyListener</c>: Enter/Tab complete the edit and select an item, Escape
    /// leaves the editor, the arrow keys refresh the popup, and printable keys filter (through
    /// <see cref="ComboBox.TextUpdate"/> â†’ <see cref="Run"/>).
    /// </summary>
    /// <param name="e">the key event.</param>
    public void KeyPressed(KeyEventArgs e)
    {
        if (!IsAutoReducible())
        {
            return;
        }

        if (e.Control || e.Alt || e.Shift)
        {
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Enter:
            case Keys.Tab:
            {
                //	Enter/Tab complete editing and select the item.
                var selected = SelectedItem ?? (GetItemCount() > 0 ? GetItemAt(0) : null);
                SetSelectedItem(selected);
                break;
            }

            case Keys.Escape:
                //	Escape ends editing and rejects the focus of the editor.
                Parent?.SelectNextControl(this, true, true, true, true);
                break;

            case Keys.Up:
            case Keys.Down:
                //	Up/Down select a new value; the popup is refreshed after the key has been processed.
                RunDeferred(UpdatePopupMenu);
                break;

            default:
                //	Printable keys are handled by TextUpdate -> Run() in the port (the Java listener queued the same filter
                //	step deferred); nothing else to do here beyond stopping selection.
                break;
        }
    }

    /// <summary>
    /// The deferred filter step (Java's <c>invoker</c> <c>Runnable.run</c>): rebuilds the reducible model with filtering.
    /// </summary>
    public void Run() => UpdateReducibleModel(true);

    /// <summary>
    /// The deferred popup refresh (Java's <c>updateMenu</c> <c>Runnable.run</c>): hides the popup, re-lays out the parent and
    /// shows the (possibly changed) list again.
    /// </summary>
    public void UpdatePopupMenu()
    {
        DroppedDown = false;
        Parent?.PerformLayout();
        Parent?.Invalidate();
        ShowPopupPreservingText();
    }

    /// <summary>Runs an action through <see cref="Control.BeginInvoke(Delegate)"/> when possible, otherwise directly.</summary>
    /// <param name="action">the action.</param>
    private void RunDeferred(Action action)
    {
        if (IsHandleCreated)
        {
            _ = BeginInvoke(action);
            return;
        }

        action();
    }

    /// <summary>Not used (Java <c>propertyChange</c> override is empty).</summary>
    /// <param name="evt">the event.</param>
    public void PropertyChange(PropertyChangeEvent evt) => _ = evt;

    /// <summary>Registers a value-change listener (no-op, as in Java).</summary>
    /// <param name="listener">the listener.</param>
    public void AddValueChangeListener(ValueChangeListener listener) => _ = listener;

    /// <summary>Registers a vetoable-change listener (no-op, as in Java).</summary>
    /// <param name="listener">the listener.</param>
    public void AddVetoableChangeListener(IVetoableChangeListener listener) => _ = listener;

    /// <summary>The field this editor shows: none, as in Java.</summary>
    /// <returns><see langword="null"/>.</returns>
    public GridField? GetField() => null;

    /// <summary>The kind of change a <see cref="ListDataListener"/> is told about (Swing <c>ListDataEvent</c> types).</summary>
    public enum ListDataEventType
    {
        /// <summary>The contents changed as a whole (Java <c>ListDataEvent.CONTENTS_CHANGED</c>).</summary>
        ContentsChanged,

        /// <summary>An interval was added (Java <c>ListDataEvent.INTERVAL_ADDED</c>).</summary>
        IntervalAdded,

        /// <summary>An interval was removed (Java <c>ListDataEvent.INTERVAL_REMOVED</c>).</summary>
        IntervalRemoved,
    }

    /// <summary>
    /// Payload of a model change. Substitute for Swing's <c>ListDataEvent</c>: it keeps the kind of change and the affected
    /// index range (<c>INDEX0</c>/<c>INDEX1</c>).
    /// </summary>
    public sealed class ListDataEventArgs : EventArgs
    {
        /// <summary>Creates the event payload.</summary>
        /// <param name="type">the kind of change.</param>
        /// <param name="index0">the first affected index.</param>
        /// <param name="index1">the last affected index.</param>
        public ListDataEventArgs(ListDataEventType type, int index0, int index1)
        {
            Type = type;
            Index0 = index0;
            Index1 = index1;
        }

        /// <summary>The kind of change.</summary>
        public ListDataEventType Type { get; }

        /// <summary>The first affected index.</summary>
        public int Index0 { get; }

        /// <summary>The last affected index.</summary>
        public int Index1 { get; }
    }

    /// <summary>
    /// Model-change listener. Substitute for Swing's <c>javax.swing.event.ListDataListener</c>: the same three callbacks,
    /// typed with <see cref="ListDataEventArgs"/>.
    /// </summary>
    public interface ListDataListener
    {
        /// <summary>The contents changed (Java <c>contentsChanged</c>).</summary>
        /// <param name="e">the change.</param>
        void ContentsChanged(ListDataEventArgs e);

        /// <summary>An interval was added (Java <c>intervalAdded</c>).</summary>
        /// <param name="e">the change.</param>
        void IntervalAdded(ListDataEventArgs e);

        /// <summary>An interval was removed (Java <c>intervalRemoved</c>).</summary>
        /// <param name="e">the change.</param>
        void IntervalRemoved(ListDataEventArgs e);
    }
}