namespace Compiere.Swing;

/// <summary>
/// Column-control button of an ADempiere table: a button whose popup toggles the visibility of the table's columns and
/// hosts additional column-configuration actions. Port of <c>org.compiere.swing.CColumnControlButton</c> (891 Java
/// lines, itself adapted from SwingX's <c>org.jdesktop.swingx.table.ColumnControlButton</c>).
/// </summary>
/// <remarks>
/// <para><b>What is ported.</b> Everything that is this class's own logic: the per-column
/// <see cref="ColumnVisibilityAction"/> (state kept in sync with <see cref="CTable.IsColumnVisible"/> /
/// <see cref="CTable.SetColumnVisibility"/>), the <see cref="COLUMN_CONTROL_MARKER"/>-keyed additional-action mechanism,
/// the lazy popup with the show/hide bookkeeping and sizing, the table/column listener wiring, and the button setup
/// (icon, "action" click, focusability).</para>
/// <para><b>Documented gap — SwingX/JGoodies types.</b> The Java class extends
/// <c>org.jdesktop.swingx.table.ColumnControlButton</c> and uses <c>ColumnControlPopup</c>, <c>VerticalLayout</c>,
/// <c>AbstractActionExt</c>, <c>ActionContainerFactory</c> and <c>ColumnControlIcon</c>; none of those ship with the port
/// and none is faked. Each is substituted by a real implementation of the behaviour this file needs:</para>
/// <list type="bullet">
/// <item><c>ColumnControlPopup</c> → the nested <see cref="ColumnControlPopup"/> interface with the same six members
/// (<c>updateUI</c>, <c>toggleVisibility</c>, <c>applyComponentOrientation</c>, <c>removeAll</c>,
/// <c>addVisibilityActionItems</c>, <c>addAdditionalActionItems</c>).</item>
/// <item><c>AbstractActionExt</c>/<c>javax.swing.Action</c> → the nested <see cref="ColumnControlAction"/> base class,
/// carrying exactly the members this file consumes: <c>NAME</c>, <c>ENABLED</c>, <c>SMALL_ICON</c>,
/// <c>ACTION_COMMAND</c>, the state-action flag, the selected flag, <c>itemStateChanged</c> and
/// <c>actionPerformed</c>. The SwingX members this class never reads (large icon, descriptions, mnemonic, accelerator,
/// group, <c>dispose</c>) are not carried over. Swing's bean <c>firePropertyChange("selected", …)</c> becomes
/// <see cref="ColumnControlAction.SelectedChanged"/>.</item>
/// <item><c>ActionContainerFactory.createButton(Action)</c> → the popup's <c>createMenuItem</c>,
/// which materialises an additional action as a <see cref="CMenuItem"/> (the popup is a menu, so the factory's
/// <c>JButton</c> has no place in it).</item>
/// <item><c>VerticalLayout</c> + <c>JPanel</c> + <c>JScrollPane</c> + <c>JPopupMenu</c> → one
/// <see cref="ContextMenuStrip"/>. A <see cref="ToolStrip"/> hosts <see cref="ToolStripItem"/>s, not arbitrary
/// controls, so the Java vertical panel of <c>JCheckBox</c> components collapses into the strip's item collection; the
/// <c>JScrollPane</c> collapses into the strip's own overflow scrolling (<see cref="ToolStripDropDown"/> shows its
/// up/down arrows). Consequently <c>getPanelMenu()</c>, <c>getScroller()</c> and <c>createScroller()</c> are not carried
/// over — their roles are <see cref="ToolStrip.Items"/> and the built-in scrolling, documented here instead of
/// being stubbed.</item>
/// <item><c>ColumnControlIcon</c> (SwingX's painted glyph) → the constructor keeps the caller-supplied image
/// (<c>Icon</c> → <see cref="Image"/>). The ported <see cref="CTable"/> now creates the control itself
/// (<see cref="CTable.CreateDefaultColumnControl"/>) and passes the Font Awesome <c>fa-table-columns</c> glyph rendered
/// through <c>Compiere.Apps.AIcon</c>; a caller can still construct the button with any <see cref="Image"/>. A
/// <see langword="null"/> image yields a glyph-less button, exactly like a Java button set up with a
/// <see langword="null"/> icon.</item>
/// </list>
/// <para><b>The table's action map.</b> Java reads the additional actions from <c>table.getActionMap()</c>
/// (<c>allKeys()</c> filtered by <see cref="IsColumnControlActionKey"/>, sorted, then <c>get(key)</c>). A WinForms control
/// has no action map, so the ported <see cref="CTable"/> keeps one explicitly (<see cref="CTable.PutAction"/>/
/// <see cref="CTable.GetAction"/>/<see cref="CTable.GetActionMapKeys"/>), and the default button created by
/// <see cref="CTable.CreateDefaultColumnControl"/> is a small subclass that forwards these two overridable lookups to it.
/// The Java application's own <c>CTable</c> contributes no <c>"column."</c>-prefixed action, so a plain table's popup
/// shows visibility entries only; the ported <see cref="Compiere.Grid.VTable"/> registers its <c>"column.packAll"</c>
/// "Size All Column" action there, exactly as Java's <c>VTable</c> did, so a grid table's popup also offers it. The
/// overridable hooks stay available for subclass-specific actions.</para>
/// <para><b>Documented gap — popup toggle handshake.</b> Java obtains the <c>"doNotCancelPopup"</c> client property from a
/// throw-away <c>JComboBox</c> and puts it on the button so that the button's own press does not cancel the popup before
/// the action toggles it. <see cref="ClientProperties"/> could store the value, but WinForms'
/// <see cref="ToolStripDropDown"/> has no "do not cancel" switch; instead a press outside the strip (including the
/// owner button) dismisses it, and <see cref="DefaultColumnControlPopup.ToggleVisibility"/> recognises that dismissal and
/// does not immediately reopen the popup. See the method's remarks for the residual difference.</para>
/// <para><b>Java → C# substitutions.</b></para>
/// <list type="bullet">
/// <item><c>JButton</c> → <see cref="CButton"/>; <c>setAction(Action)</c> → the button image plus a click handler (the
/// port has no <c>Action</c> value map); <c>getAction().setEnabled(…)</c> → <see cref="Control.Enabled"/>.</item>
/// <item><c>JPopupMenu</c>/<c>JCheckBox</c>/<c>JSeparator</c>/<c>Box.createVerticalStrut</c>/<c>JComboBox</c> →
/// <see cref="ContextMenuStrip"/>/<see cref="CCheckBoxMenuItem"/>/<see cref="ToolStripSeparator"/>/no spacing
/// (a <see cref="ToolStrip"/> spaces itself)/not needed (see the handshake gap).</item>
/// <item><c>JComponent</c> → <see cref="Control"/>; <c>ComponentOrientation</c> → <see cref="Control.RightToLeft"/>;
/// <c>getComponentOrientation().isLeftToRight()</c> → <c>RightToLeft != Yes</c>.</item>
/// <item><c>TableColumn</c> → <see cref="DataGridViewColumn"/>, <c>getHeaderValue</c> → <see cref="DataGridViewColumn.HeaderText"/>,
/// <c>getIdentifier</c> → <see cref="DataGridViewColumn.Name"/>, <c>getPreferredWidth</c> → <see cref="DataGridViewColumn.Width"/>.</item>
/// <item><c>TableColumnModel(ListDataEvent)</c> → <see cref="DataGridView.ColumnAdded"/>,
/// <see cref="DataGridView.ColumnRemoved"/> (populate from scratch) and
/// <see cref="DataGridView.ColumnDisplayIndexChanged"/> (Java's <c>columnMoved</c> body is empty, so it is not wired);
/// <c>columnMarginChanged</c>/<c>columnSelectionChanged</c> have empty Java bodies too — the listener methods are kept but
/// not subscribed.</item>
/// <item><c>PropertyChangeListener</c> on the table → <see cref="Control.EnabledChanged"/> (the <c>enabled</c> key; a
/// grid has no <c>columnModel</c> property, that change is surfaced by the three column events instead).</item>
/// <item><c>PropertyChangeListener</c> on a <c>TableColumn</c> (<c>"visible"</c>/<c>"headerValue"</c>) →
/// <see cref="DataGridView.ColumnStateChanged"/> / <see cref="DataGridView.ColumnHeaderCellChanged"/> on the owning grid,
/// filtered to the action's column. Note that a plain <c>JTable</c>'s <c>TableColumn</c> has no <c>visible</c> property
/// (Java's <c>CTable</c> hides columns with the <c>TableCellNone</c> trick, not with <c>setVisible</c>), so the Java
/// listener is effectively dormant; the port wires the real .NET events, which makes programmatic visibility changes
/// synchronise the check box (a documented improvement of the port, not a change of contract). The port-only
/// <c>m_settingColumn</c> guard keeps the change the action itself makes from feeding back into the action.</item>
/// <item><c>Dimension</c> → <see cref="Size"/>; <c>Insets</c>/<c>setMargin</c> → <see cref="Padding"/>;
/// <c>setPopupSize</c> → <see cref="Control.MaximumSize"/> (a <see cref="ToolStripDropDown"/> sizes itself);
/// <c>getComponentCount()</c> → <c>Items.Count</c>.</item>
/// <item><c>SwingUtilities.updateComponentTreeUI</c> → <see cref="DefaultColumnControlPopup.UpdateUI"/>, which applies the
/// <c>MenuItem.background</c> UI colour to the strip (the port has no look-and-feel delegate tree).
/// <c>UIManager.getIcon</c> is not needed (see the icon item) and the ported <see cref="UIManager"/> has no icon lookup.</item>
/// <item><c>setFocusPainted(false)</c>/<c>setFocusable(false)</c> → <see cref="Control.TabStop"/> set to
/// <see langword="false"/> plus a non-selectable control style; WinForms paints no focus cue for a button that can never
/// take focus, so the first call has no separate flag.</item>
/// <item><c>synchronized setSelected</c> → <c>lock (this)</c> (the Java instance monitor);
/// <c>Enumeration</c> → <c>foreach</c>; <c>Collections.unmodifiableList</c> → <c>List.AsReadOnly()</c>;
/// <c>String.valueOf</c> → <c>ToString</c>; <c>startsWith</c> → <c>StartsWith(…, StringComparison.Ordinal)</c>
/// with <see cref="StringComparison.Ordinal"/>; <c>firePropertyChange(…)</c> → .NET events;
/// <c>serialVersionUID</c> → <see cref="SerialVersionUid"/> constants.</item>
/// </list>
/// <para><b>Port-only members (reported with this file).</b> <see cref="GetTableActionMapKeys"/> and
/// <see cref="GetTableAction"/> are the overridable action-map lookups (the default <see cref="CTable"/>-created button
/// overrides them to read <see cref="CTable.GetActionMapKeys"/>/<see cref="CTable.GetAction"/>); the visible-column count in
/// <see cref="ColumnVisibilityAction"/> implements the absent <see cref="CTable"/> column-count member (Java's
/// <c>getColumnCount()</c> counts the visible columns); <see cref="DefaultColumnControlPopup"/> keeps the dismissed-popup
/// flag and the "keep open for a check box" flag that reproduce the SwingX popup's behaviour on a
/// <see cref="ContextMenuStrip"/>.</para>
/// </remarks>
public class CColumnControlButton : CButton
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 3052540263336100861L;

    /// <summary>Marker to auto-recognize actions which should be added to the popup (Java <c>COLUMN_CONTROL_MARKER</c>).</summary>
    public const string COLUMN_CONTROL_MARKER = "column.";

    /// <summary>The popup implementation (Java <c>popup</c>, exposed for testing).</summary>
    protected ColumnControlPopup? popup;

    /// <summary>
    /// The table which is controlled by this button (Java field <c>table</c>). Assigned by <see cref="InstallTable"/> before
    /// any listener or visibility action is created.
    /// </summary>
    private CTable m_table = null!;

    /// <summary>Listener for table property changes (Java <c>tablePropertyChangeListener</c>).</summary>
    private TablePropertyChangeListener? m_tablePropertyChangeListener;

    /// <summary>Listener for the table's column model (Java <c>columnModelListener</c>, package-private in Java).</summary>
    protected ColumnModelListener? columnModelListener;

    /// <summary>The list of actions for column menu items (Java <c>columnVisibilityActions</c>).</summary>
    private List<ColumnVisibilityAction>? m_columnVisibilityActions;

    /// <summary>
    /// Creates a column control button for the table. The button uses the given icon and has no text (Java
    /// <c>CColumnControlButton(CTable, Icon)</c>).
    /// </summary>
    /// <param name="table">the table controlled by this component.</param>
    /// <param name="icon">the icon to show (Swing <c>Icon</c> → <see cref="Image"/>).</param>
    public CColumnControlButton(CTable table, Image? icon)
    {
        ArgumentNullException.ThrowIfNull(table);
        Init();
        CreateControlAction(icon);
        InstallTable(table);
        //	Java: Swing calls updateUI() when the button's UI is installed; WinForms never does, so the port calls it once
        //	to apply the LAF-independent margin and to realise the popup.
        UpdateUI();
    }

    /// <summary>The table controlled by this button (Java field <c>table</c>).</summary>
    private CTable Table => m_table;

    /// <summary>
    /// Reproduces the Java <c>updateUI</c> override: the LAF-independent margin becomes the button padding and the popup
    /// re-reads the UI defaults (Java <c>updateUI</c>).
    /// </summary>
    public void UpdateUI()
    {
        //	Java: super.updateUI() - a WinForms control has no ComponentUI to re-install.
        //	Java: setMargin(new Insets(1, 2, 2, 1)) - "Make this LAF-independent".
        Padding = new Padding(1, 2, 2, 1);
        GetColumnControlPopup().UpdateUI();
    }

    /// <summary>
    /// Toggles the popup component's visibility; called by this control's default action (Java <c>togglePopup</c>).
    /// </summary>
    public void TogglePopup() => GetColumnControlPopup().ToggleVisibility(this);

    /// <summary>
    /// Applies the component orientation to the button and its popup (Java <c>applyComponentOrientation</c>).
    /// </summary>
    /// <param name="leftToRight">whether the orientation is left-to-right (Java
    /// <c>ComponentOrientation.isLeftToRight()</c>).</param>
    public void ApplyComponentOrientation(bool leftToRight)
    {
        //	Java: super.applyComponentOrientation(o) — ComponentOrientation has no WinForms counterpart, RightToLeft is
        //	the closest value.
        RightToLeft = leftToRight
            ? System.Windows.Forms.RightToLeft.No
            : System.Windows.Forms.RightToLeft.Yes;
        GetColumnControlPopup().ApplyComponentOrientation(leftToRight);
    }

    /// <summary>
    /// Returns the popup component for user interaction, lazily creating it if necessary (Java
    /// <c>getColumnControlPopup</c>).
    /// </summary>
    /// <returns>the popup, guaranteed to be not <see langword="null"/>.</returns>
    protected ColumnControlPopup GetColumnControlPopup()
        => popup ??= CreateColumnControlPopup();

    /// <summary>
    /// Factory method returning a <see cref="ColumnControlPopup"/>; subclasses can override to hook custom implementations
    /// (Java <c>createColumnControlPopup</c>).
    /// </summary>
    /// <returns>the popup used.</returns>
    protected virtual ColumnControlPopup CreateColumnControlPopup() => new DefaultColumnControlPopup(this);

    /// <summary>
    /// Adjusts the internal state after the table's column model has changed: detaches the listener from the old table,
    /// repopulates the popup and attaches to the current one (Java <c>updateFromColumnModelChange</c>).
    /// </summary>
    /// <param name="oldTable">the table whose column events had been listened to (Java's old
    /// <c>TableColumnModel</c>), or <see langword="null"/> on the first install.</param>
    protected void UpdateFromColumnModelChange(CTable? oldTable)
    {
        if (oldTable is not null && columnModelListener is not null)
        {
            oldTable.ColumnAdded -= columnModelListener.ColumnAdded;
            oldTable.ColumnRemoved -= columnModelListener.ColumnRemoved;
        }

        PopulatePopup();

        var listener = GetColumnModelListener();
        var table = Table;
        table.ColumnAdded += listener.ColumnAdded;
        table.ColumnRemoved += listener.ColumnRemoved;
        //	Java: columnMoved/columnMarginChanged/columnSelectionChanged have empty bodies and are not wired to
        //	ColumnDisplayIndexChanged/ColumnWidthChanged/selection events, which would be the same no-op.
    }

    /// <summary>
    /// Synchronises this button's enabled state with the table's (Java <c>updateFromTableEnabledChanged</c>).
    /// </summary>
    protected void UpdateFromTableEnabledChanged()
    {
        //	Java: getAction().setEnabled(table.isEnabled()).
        Enabled = Table.Enabled;
    }

    /// <summary>
    /// Populates the popup from scratch: clears it, then creates and adds the column-visibility actions and the additional
    /// actions (Java <c>populatePopup</c>).
    /// </summary>
    protected void PopulatePopup()
    {
        ClearAll();
        CreateVisibilityActions();
        AddVisibilityActionItems();
        AddAdditionalActionItems();
    }

    /// <summary>
    /// Removes all components from the popup, making sure to release all column-visibility actions (Java
    /// <c>clearAll</c>).
    /// </summary>
    protected void ClearAll()
    {
        ClearColumnVisibilityActions();
        GetColumnControlPopup().RemoveAll();
    }

    /// <summary>Releases the actions and clears the list of actions (Java <c>clearColumnVisibilityActions</c>).</summary>
    protected void ClearColumnVisibilityActions()
    {
        if (m_columnVisibilityActions is null)
        {
            return;
        }

        foreach (var action in m_columnVisibilityActions)
        {
            action.ReleaseColumn();
        }

        m_columnVisibilityActions.Clear();
    }

    /// <summary>
    /// Adds the visibility actions to the popup view (Java <c>addVisibilityActionItems</c>).
    /// </summary>
    /// <remarks>PRE: the visibility actions are populated before this is called.</remarks>
    protected void AddVisibilityActionItems()
        => GetColumnControlPopup().AddVisibilityActionItems(GetColumnVisibilityActions().AsReadOnly());

    /// <summary>
    /// Adds the additional actions to the popup; does nothing when there are none (Java
    /// <c>addAdditionalActionItems</c>).
    /// </summary>
    protected void AddAdditionalActionItems()
        => GetColumnControlPopup().AddAdditionalActionItems(GetAdditionalActions().AsReadOnly());

    /// <summary>
    /// Creates a <see cref="ColumnVisibilityAction"/> for every column that should be togglable via the column control —
    /// here, every column of the table (Java <c>createVisibilityActions</c>).
    /// </summary>
    protected void CreateVisibilityActions()
    {
        //	Java: Enumeration<TableColumn> columns = table.getColumnModel().getColumns(), skipping columns whose
        //	header value is null. DataGridViewColumn.HeaderText is never null in WinForms, so every column qualifies.
        foreach (DataGridViewColumn column in Table.Columns)
        {
            var action = CreateColumnVisibilityAction(column);
            if (action is not null)
            {
                GetColumnVisibilityActions().Add(action);
            }
        }
    }

    /// <summary>
    /// Creates and returns a <see cref="ColumnVisibilityAction"/> for the given column; the return value may be
    /// <see langword="null"/> if the column must not be togglable (Java <c>createColumnVisibilityAction</c>).
    /// </summary>
    /// <param name="column">the column to use for the action.</param>
    /// <returns>the action, or <see langword="null"/>.</returns>
    protected virtual ColumnVisibilityAction CreateColumnVisibilityAction(DataGridViewColumn column)
        => new(this, column);

    /// <summary>
    /// Lazily creates and returns the list of visibility actions (Java <c>getColumnVisibilityActions</c>).
    /// </summary>
    /// <returns>the list, guaranteed to be not <see langword="null"/>.</returns>
    protected List<ColumnVisibilityAction> GetColumnVisibilityActions()
        => m_columnVisibilityActions ??= new List<ColumnVisibilityAction>();

    /// <summary>
    /// Returns the additional actions to add to the popup: Java looks them up in the table's action map by the keys
    /// returned from <see cref="GetColumnControlActionKeys"/> (Java <c>getAdditionalActions</c>).
    /// </summary>
    /// <returns>the list of additional actions; empty for the ported table (see the class remarks).</returns>
    protected virtual List<ColumnControlAction> GetAdditionalActions()
    {
        var actionKeys = GetColumnControlActionKeys();
        var actions = new List<ColumnControlAction>(actionKeys.Count);
        foreach (var key in actionKeys)
        {
            //	Java: actions.add(table.getActionMap().get(key)) — the ported table has no action map, see GetTableAction.
            var action = GetTableAction(key);
            if (action is not null)
            {
                actions.Add(action);
            }
        }

        return actions;
    }

    /// <summary>
    /// Returns the keys of the table's action map (Java <c>table.getActionMap().allKeys()</c>).
    /// </summary>
    /// <remarks>
    /// <b>Port-only member.</b> A WinForms control has no action map and the ported <see cref="CTable"/> installs none, so
    /// this method of the missing table API returns no key. Override it (together with <see cref="GetTableAction"/>) to
    /// expose column actions — a SwingX <c>JXTable</c>, for example, contributes <c>column.packAll</c>,
    /// <c>column.packSelected</c> and <c>column.horizontalScroll</c>. See the class remarks for why the Java application's
    /// <c>CTable</c> exposes none of them either.
    /// </remarks>
    /// <returns>the action-map keys, empty in the port.</returns>
    protected virtual IReadOnlyCollection<object> GetTableActionMapKeys() => Array.Empty<object>();

    /// <summary>
    /// Looks up one action of the table's action map by key (Java <c>table.getActionMap().get(key)</c>).
    /// </summary>
    /// <remarks>
    /// <b>Port-only member.</b> Implements the other half of the absent <see cref="CTable"/> action map; it returns
    /// <see langword="null"/> because no action map exists. See <see cref="GetTableActionMapKeys"/>.
    /// </remarks>
    /// <param name="actionKey">the action key.</param>
    /// <returns>the action, or <see langword="null"/>.</returns>
    protected virtual ColumnControlAction? GetTableAction(object actionKey)
    {
        _ = actionKey;
        return null;
    }

    /// <summary>
    /// Looks up and returns the action keys of the table's action map that should be included in the popup, sorted by key
    /// (Java <c>getColumnControlActionKeys</c>).
    /// </summary>
    /// <returns>the action keys of the table's action-map entries to include in the popup.</returns>
    protected virtual IReadOnlyList<object> GetColumnControlActionKeys()
    {
        var columnKeys = new List<object>();
        foreach (var key in GetTableActionMapKeys())
        {
            if (IsColumnControlActionKey(key))
            {
                columnKeys.Add(key);
            }
        }

        //	Java: Collections.sort(columnKeys) — the filter above only accepts Strings, so the natural ordering is ordinal.
        columnKeys.Sort((left, right) => string.CompareOrdinal((string)left, (string)right));
        return columnKeys;
    }

    /// <summary>
    /// Whether an action key marks an action that is included in the popup: a <see cref="string"/> starting with
    /// <see cref="COLUMN_CONTROL_MARKER"/> (Java <c>isColumnControlActionKey</c>).
    /// </summary>
    /// <param name="actionKey">a key in the table's action map.</param>
    /// <returns><see langword="true"/> when the key belongs to a column-control action.</returns>
    protected bool IsColumnControlActionKey(object? actionKey)
        => actionKey is string key && key.StartsWith(COLUMN_CONTROL_MARKER, StringComparison.Ordinal);

    /// <summary>
    /// Installs the table: remembers it, subscribes to its enabled changes, wires the column listener and synchronises
    /// the enabled state (Java <c>installTable</c>).
    /// </summary>
    /// <param name="table">the table.</param>
    private void InstallTable(CTable table)
    {
        m_table = table;
        table.EnabledChanged += GetTablePropertyChangeListener().EnabledChanged;
        UpdateFromColumnModelChange(null);
        UpdateFromTableEnabledChanged();
    }

    /// <summary>
    /// Initialises the column control button's GUI (Java <c>init</c>).
    /// </summary>
    private void Init()
    {
        //	Java: setFocusPainted(false) — WinForms paints the focus cue only on a focused button, and the button below
        //	cannot take focus, so no separate flag exists (documented gap).
        //	Java: setFocusable(false).
        TabStop = false;
        SetStyle(ControlStyles.Selectable, false);
        //	Java: a throw-away JComboBox supplies the "doNotCancelPopup" client property which is copied onto the button.
        //	WinForms has no such switch; see the class remarks and DefaultColumnControlPopup.ToggleVisibility.
    }

    /// <summary>
    /// Realises the button's default action: its icon and the click handler that toggles the popup (Java
    /// <c>createControlAction</c> plus <c>setAction</c>).
    /// </summary>
    /// <param name="icon">the icon to use.</param>
    private void CreateControlAction(Image? icon)
    {
        //	Java: Action.SMALL_ICON.
        Image = icon;
        //	Java: actionPerformed → togglePopup().
        Click += OnControlActionPerformed;
    }

    /// <summary>Performs the button's control action (Java's anonymous <c>actionPerformed</c>).</summary>
    /// <param name="sender">the event source.</param>
    /// <param name="e">the event.</param>
    private void OnControlActionPerformed(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        TogglePopup();
    }

    /// <summary>
    /// Returns the listener to the table's property changes, lazily created if necessary (Java
    /// <c>getTablePropertyChangeListener</c>).
    /// </summary>
    /// <returns>the table listener, guaranteed to be not <see langword="null"/>.</returns>
    protected TablePropertyChangeListener GetTablePropertyChangeListener()
        => m_tablePropertyChangeListener ??= CreateTablePropertyChangeListener();

    /// <summary>
    /// Creates the listener to the table's property changes; subclasses are free to roll their own (Java
    /// <c>createTablePropertyChangeListener</c>).
    /// </summary>
    /// <returns>the listener to use with the table.</returns>
    protected virtual TablePropertyChangeListener CreateTablePropertyChangeListener() => new(this);

    /// <summary>
    /// Returns the listener to the table's column model, lazily created if necessary (Java
    /// <c>getColumnModelListener</c>).
    /// </summary>
    /// <returns>the column listener, guaranteed to be not <see langword="null"/>.</returns>
    protected ColumnModelListener GetColumnModelListener()
        => columnModelListener ??= CreateColumnModelListener();

    /// <summary>
    /// Creates the listener to the column model; subclasses are free to roll their own (Java
    /// <c>createColumnModelListener</c>). The listener reacts to "real" column additions and removals by repopulating the
    /// popup.
    /// </summary>
    /// <returns>the listener to use with the table's column model.</returns>
    protected virtual ColumnModelListener CreateColumnModelListener() => new(this);

    /// <summary>
    /// A column-control action: the port's substitute for Swing's <c>javax.swing.Action</c> and SwingX's
    /// <c>org.jdesktop.swingx.action.AbstractActionExt</c>.
    /// </summary>
    /// <remarks>
    /// <para>Java's <c>AbstractActionExt</c> extends <c>AbstractAction</c> and adds the state-action/selected contract;
    /// SwingX does not ship with the port and a value-map <c>Action</c> has no WinForms counterpart, so this class
    /// implements the members this file actually uses — name, enabled flag, small icon, action command, the state-action
    /// flag, the selected flag, <c>itemStateChanged</c> and <c>actionPerformed</c>. The SwingX members
    /// <c>ColumnControlButton</c> never reads (large icon, short/long description, mnemonic, accelerator, group,
    /// <c>dispose</c>) are not carried over; a caller-supplied additional action can override
    /// <see cref="ActionPerformed"/> to attach behaviour.</para>
    /// <para>The Swing bean <c>firePropertyChange("selected", old, new)</c> becomes
    /// <see cref="SelectedChanged"/>; the event argument is the new selected state, which is the only value the popup's
    /// check box needs (old/new pair collapsed, documented). <c>synchronized setSelected</c> becomes <c>lock (this)</c>.
    /// </para>
    /// </remarks>
    public class ColumnControlAction
    {
        /// <summary>Name of the action (Java <c>Action.NAME</c>).</summary>
        private string? m_name;

        /// <summary>Enabled flag (Java <c>Action.ENABLED</c>).</summary>
        private bool m_enabled = true;

        /// <summary>Selected flag (SwingX <c>AbstractActionExt.selected</c>).</summary>
        private bool m_selected;

        /// <summary>State-action flag (SwingX <c>AbstractActionExt.IS_STATE</c>).</summary>
        private bool m_stateAction;

        /// <summary>Action command (Java <c>Action.ACTION_COMMAND_KEY</c>, an object in SwingX).</summary>
        private object? m_actionCommand;

        /// <summary>Small icon (Java <c>Action.SMALL_ICON</c>).</summary>
        private Image? m_smallIcon;

        /// <summary>Creates an action with the given name (Java <c>AbstractActionExt(String)</c>).</summary>
        /// <param name="name">the action name, or <see langword="null"/>.</param>
        public ColumnControlAction(string? name) => m_name = name;

        /// <summary>Raised when <see cref="IsSelected"/> changes or is forced, carrying the new state (Swing
        /// <c>firePropertyChange("selected", …)</c>).</summary>
        public event EventHandler<SelectedEventArgs>? SelectedChanged;

        /// <summary>The action name (Java <c>getName</c>).</summary>
        /// <returns>the name, or <see langword="null"/>.</returns>
        public string? GetName() => m_name;

        /// <summary>Sets the action name (Java <c>setName</c>).</summary>
        /// <param name="name">the name.</param>
        public void SetName(string? name) => m_name = name;

        /// <summary>Whether the action is enabled (Java <c>isEnabled</c>).</summary>
        /// <returns>the flag.</returns>
        public bool IsEnabled() => m_enabled;

        /// <summary>Enables or disables the action (Java <c>setEnabled</c>).</summary>
        /// <param name="enabled">the flag.</param>
        public void SetEnabled(bool enabled) => m_enabled = enabled;

        /// <summary>Whether this is a state action (SwingX <c>isStateAction</c>).</summary>
        /// <returns>the flag.</returns>
        public bool IsStateAction() => m_stateAction;

        /// <summary>Marks this as a state action (SwingX <c>setStateAction()</c>).</summary>
        public void SetStateAction() => SetStateAction(true);

        /// <summary>Sets the state-action flag (SwingX <c>setStateAction(boolean)</c>).</summary>
        /// <param name="stateAction">the flag.</param>
        public void SetStateAction(bool stateAction) => m_stateAction = stateAction;

        /// <summary>Whether the action is currently selected (SwingX <c>isSelected</c>).</summary>
        /// <returns>the flag.</returns>
        public bool IsSelected() => m_selected;

        /// <summary>
        /// Sets the selected state and raises <see cref="SelectedChanged"/> when it changes (SwingX
        /// <c>synchronized setSelected</c>).
        /// </summary>
        /// <param name="selected">the new state.</param>
        public virtual void SetSelected(bool selected)
        {
            //	Java: synchronized method — locks this instance.
            lock (this)
            {
                if (m_selected == selected)
                {
                    return;
                }

                m_selected = selected;
                OnSelectedChanged(selected);
            }
        }

        /// <summary>The action command (SwingX <c>getActionCommand</c>).</summary>
        /// <returns>the command, or <see langword="null"/>.</returns>
        public object? GetActionCommand() => m_actionCommand;

        /// <summary>Sets the action command (SwingX <c>setActionCommand(Object)</c>).</summary>
        /// <param name="actionCommand">the command.</param>
        public void SetActionCommand(object? actionCommand) => m_actionCommand = actionCommand;

        /// <summary>The small icon (SwingX <c>getSmallIcon</c>).</summary>
        /// <returns>the icon, or <see langword="null"/>.</returns>
        public Image? GetSmallIcon() => m_smallIcon;

        /// <summary>Sets the small icon (SwingX <c>setSmallIcon</c>).</summary>
        /// <param name="smallIcon">the icon.</param>
        public void SetSmallIcon(Image? smallIcon) => m_smallIcon = smallIcon;

        /// <summary>
        /// Handles an item state change of an attached check box: for a state action the selected state follows it
        /// (SwingX <c>itemStateChanged</c>).
        /// </summary>
        /// <param name="selected">the new item state.</param>
        public virtual void ItemStateChanged(bool selected)
        {
            if (IsStateAction())
            {
                SetSelected(selected);
            }
        }

        /// <summary>Performs the action (Java <c>actionPerformed</c>); the base implementation does nothing.</summary>
        public virtual void ActionPerformed()
        {
        }

        /// <summary>Raises <see cref="SelectedChanged"/> with the new state (Swing <c>firePropertyChange</c>).</summary>
        /// <param name="selected">the new state.</param>
        protected virtual void OnSelectedChanged(bool selected)
            => SelectedChanged?.Invoke(this, new SelectedEventArgs(selected));

        /// <summary>The event argument of <see cref="SelectedChanged"/>: the new selected state.</summary>
        public sealed class SelectedEventArgs : EventArgs
        {
            /// <summary>Creates the event argument.</summary>
            /// <param name="selected">the new selected state.</param>
            public SelectedEventArgs(bool selected) => Selected = selected;

            /// <summary>The new selected state.</summary>
            public bool Selected { get; }
        }
    }

    /// <summary>
    /// A specialised action keeping in sync with a <see cref="DataGridViewColumn"/>'s visibility. Port of the Java inner
    /// class <c>CColumnControlButton.ColumnVisibilityAction</c> (a SwingX <c>AbstractActionExt</c> subclass).
    /// </summary>
    /// <remarks>
    /// <para>The Java class is a non-static inner class, so it reaches the enclosing button's <c>table</c> and
    /// <c>populatePopup()</c> implicitly; the port makes the outer reference explicit through the constructor's
    /// <c>owner</c> argument (the C# counterpart of the implicit reference). A client must call
    /// <see cref="ReleaseColumn"/> when the action is no longer needed — after that the action must not be used any more,
    /// exactly as Java documents.</para>
    /// <para><b>Port-only guard.</b> The Java column listener reacts to the <c>visible</c> property of a <c>TableColumn</c>,
    /// which in this application never fires; the port listens to the grid's <see cref="DataGridView.ColumnStateChanged"/>
    /// instead, and that event does fire for the visibility change the action itself makes. The
    /// <c>m_settingColumn</c> flag therefore suppresses the feedback of the action's own change (documented in the class
    /// remarks).</para>
    /// </remarks>
    public class ColumnVisibilityAction : ColumnControlAction
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public const long SerialVersionUid = -5843080042335689992L;

        /// <summary>The button this action belongs to (Java's implicit inner-class reference).</summary>
        private readonly CColumnControlButton m_owner;

        /// <summary>The column this action is synchronised with (Java <c>column</c>).</summary>
        private DataGridViewColumn? m_column;

        /// <summary>Listener to the column's property changes (Java <c>columnListener</c>).</summary>
        private ColumnPropertyChangeListener? m_columnListener;

        /// <summary>
        /// Distinguishes selection changes triggered by the column's property change from those triggered by user
        /// interaction (Java <c>fromColumn</c>, a hack around SwingX issue #212).
        /// </summary>
        private bool m_fromColumn;

        /// <summary>Port-only guard: suppresses the listener's feedback while this action changes the column's visibility.</summary>
        private bool m_settingColumn;

        /// <summary>Creates an action synchronised to the table column (Java <c>ColumnVisibilityAction(TableColumn)</c>).</summary>
        /// <param name="owner">the button (the explicit form of Java's implicit outer reference).</param>
        /// <param name="column">the column to keep synchronised to.</param>
        public ColumnVisibilityAction(CColumnControlButton owner, DataGridViewColumn column)
            : base(null)
        {
            ArgumentNullException.ThrowIfNull(owner);
            ArgumentNullException.ThrowIfNull(column);
            m_owner = owner;
            //	Java: setStateAction().
            SetStateAction();
            InstallColumn(column);
        }

        /// <summary>
        /// Releases all references to the synchronised column; the action must not be used afterwards (Java
        /// <c>releaseColumn</c>).
        /// </summary>
        public void ReleaseColumn()
        {
            if (m_column is null)
            {
                return;
            }

            var listener = m_columnListener;
            if (listener is not null)
            {
                var table = m_owner.Table;
                table.ColumnStateChanged -= listener.ColumnStateChanged;
                table.ColumnHeaderCellChanged -= listener.ColumnHeaderCellChanged;
            }

            m_column = null;
        }

        /// <summary>
        /// Handles an item state change: deselecting the last visible column is prevented by re-selecting it, every other
        /// change is applied to the column (Java <c>itemStateChanged</c>).
        /// </summary>
        /// <param name="selected">the new item state (Java <c>ItemEvent.SELECTED</c> when <see langword="true"/>).</param>
        public override void ItemStateChanged(bool selected)
        {
            //	Java: guarding against 1 leads to #212-swingx … guarding against 0 leads to hiding all columns by
            //	deselecting the menu item.
            if (!selected && GetVisibleColumnCount(m_owner.Table) <= 1 && !m_fromColumn)
            {
                Reselect();
            }
            else
            {
                SetSelected(selected);
            }
        }

        /// <summary>
        /// Sets the selected state and keeps the table's column visibility in sync (Java <c>synchronized setSelected</c>).
        /// </summary>
        /// <param name="newValue">the new state.</param>
        public override void SetSelected(bool newValue)
        {
            //	Java: synchronized override.
            lock (this)
            {
                base.SetSelected(newValue);

                var column = m_column;
                if (column is null)
                {
                    return;
                }

                var table = m_owner.Table;
                if (!newValue)
                {
                    if (table.IsColumnVisible(column))
                    {
                        SetTableVisibility(column, false);
                    }
                }
                else if (!table.IsColumnVisible(column))
                {
                    SetTableVisibility(column, true);
                }
            }
        }

        /// <summary>
        /// Does nothing; the synchronisation from the action state to the column state is done in
        /// <see cref="ItemStateChanged"/> (Java <c>actionPerformed</c> override is empty).
        /// </summary>
        public override void ActionPerformed()
        {
        }

        /// <summary>
        /// Returns the listener to the column's property changes, lazily created if necessary (Java
        /// <c>getColumnListener</c>).
        /// </summary>
        /// <returns>the column listener, guaranteed to be not <see langword="null"/>.</returns>
        protected ColumnPropertyChangeListener GetColumnListener()
            => m_columnListener ??= CreatePropertyChangeListener();

        /// <summary>
        /// Creates the listener to the column's property changes; subclasses are free to roll their own (Java
        /// <c>createPropertyChangeListener</c>).
        /// </summary>
        /// <returns>the listener to use with the column.</returns>
        protected virtual ColumnPropertyChangeListener CreatePropertyChangeListener() => new(this);

        /// <summary>
        /// Counts the table's visible columns (Java <c>table.getColumnCount()</c>, which counts the columns of the
        /// <c>TableColumnModel</c>, i.e. the visible ones).
        /// </summary>
        /// <param name="table">the table.</param>
        /// <returns>the visible-column count.</returns>
        private static int GetVisibleColumnCount(CTable table)
        {
            var count = 0;
            foreach (DataGridViewColumn column in table.Columns)
            {
                if (column.Visible)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Changes the column's visibility through the table, suppressing the listener feedback caused by the change
        /// itself (port-only guard, see the class remarks).
        /// </summary>
        /// <param name="column">the column.</param>
        /// <param name="visible">the new visibility.</param>
        private void SetTableVisibility(DataGridViewColumn column, bool visible)
        {
            m_settingColumn = true;
            try
            {
                m_owner.Table.SetColumnVisibility(column, visible);
            }
            finally
            {
                m_settingColumn = false;
            }
        }

        /// <summary>
        /// Synchronises the selected property to the column's visible state; called on change of the column's
        /// <c>visible</c> property (Java <c>updateFromColumnVisible</c>).
        /// </summary>
        /// <param name="visible">the column visibility to synchronise to.</param>
        private void UpdateFromColumnVisible(bool visible)
        {
            m_fromColumn = true;
            SetSelected(visible);
            m_fromColumn = false;
        }

        /// <summary>
        /// Synchronises the name property to the column header value; called on change of the column's
        /// <c>headerValue</c> property (Java <c>updateFromColumnHeader</c>).
        /// </summary>
        /// <param name="value">the header value.</param>
        private void UpdateFromColumnHeader(object? value)
        {
            if (value is null)
            {
                SetEnabled(false);
            }
            else
            {
                SetName(value.ToString() ?? string.Empty);
                SetEnabled(true);
            }
        }

        /// <summary>
        /// Enforces the selected state back to <see langword="true"/>; called when user interaction tried to de-select the
        /// last single visible column (Java <c>reselect</c>).
        /// </summary>
        private void Reselect()
        {
            //	Java: firePropertyChange("selected", null, Boolean.TRUE) — the attached check box re-selects itself.
            OnSelectedChanged(true);
        }

        /// <summary>
        /// Installs the column: remembers it, attaches the listener and synchronises name, action command and visibility
        /// (Java <c>installColumn</c>).
        /// </summary>
        /// <param name="column">the column.</param>
        private void InstallColumn(DataGridViewColumn column)
        {
            m_column = column;
            var table = m_owner.Table;
            var listener = GetColumnListener();
            //	Java: column.addPropertyChangeListener(getColumnListener()).
            table.ColumnStateChanged += listener.ColumnStateChanged;
            table.ColumnHeaderCellChanged += listener.ColumnHeaderCellChanged;

            UpdateFromColumnHeader(column.HeaderText);

            //	Java: #429-swing: actionCommand must be a string.
            var identifier = column.Name;
            if (identifier is not null)
            {
                SetActionCommand(identifier);
            }

            var visible = table.IsColumnVisible(column);
            UpdateFromColumnVisible(visible);
        }

        /// <summary>Reacts to a column state change of the owning table (Java's <c>"visible"</c> property listener).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        private void OnColumnStateChanged(object? sender, DataGridViewColumnStateChangedEventArgs e)
        {
            _ = sender;
            if (m_settingColumn)
            {
                return;
            }

            if (!ReferenceEquals(e.Column, m_column) || e.StateChanged != DataGridViewElementStates.Visible)
            {
                return;
            }

            UpdateFromColumnVisible(e.Column.Visible);
        }

        /// <summary>Reacts to a header cell change of the owning table (Java's <c>"headerValue"</c> property listener).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        private void OnColumnHeaderCellChanged(object? sender, DataGridViewColumnEventArgs e)
        {
            _ = sender;
            var column = m_column;
            if (column is null || !ReferenceEquals(e.Column, column))
            {
                return;
            }

            UpdateFromColumnHeader(column.HeaderText);

            //	Java: if (evt.getNewValue() == null) populatePopup() — a cleared header drops the column from the popup.
            //	HeaderText is never null in WinForms; the check is kept for the Java control flow.
            if ((object?)column.HeaderText is null)
            {
                m_owner.PopulatePopup();
            }
        }

        /// <summary>
        /// Listener to the column's property changes: the port's substitute for the Java anonymous
        /// <c>PropertyChangeListener</c> (Java <c>createPropertyChangeListener</c>).
        /// </summary>
        /// <remarks>Java reacts to the <c>visible</c> and <c>headerValue</c> properties and calls the respective
        /// <c>updateFromXX</c> methods; the port reacts to the grid events that correspond to them.</remarks>
        protected class ColumnPropertyChangeListener
        {
            /// <summary>The action this listener reports to.</summary>
            private readonly ColumnVisibilityAction m_action;

            /// <summary>Creates the listener for an action.</summary>
            /// <param name="action">the action.</param>
            public ColumnPropertyChangeListener(ColumnVisibilityAction action) => m_action = action;

            /// <summary>Reports a column state change (Java <c>"visible"</c> property change).</summary>
            /// <param name="sender">the event source.</param>
            /// <param name="e">the event.</param>
            public virtual void ColumnStateChanged(object? sender, DataGridViewColumnStateChangedEventArgs e)
                => m_action.OnColumnStateChanged(sender, e);

            /// <summary>Reports a header cell change (Java <c>"headerValue"</c> property change).</summary>
            /// <param name="sender">the event source.</param>
            /// <param name="e">the event.</param>
            public virtual void ColumnHeaderCellChanged(object? sender, DataGridViewColumnEventArgs e)
                => m_action.OnColumnHeaderCellChanged(sender, e);
        }
    }

    /// <summary>
    /// The popup contract used by the button. Port of the SwingX interface
    /// <c>org.jdesktop.swingx.table.ColumnControlPopup</c> (same six members).
    /// </summary>
    /// <remarks>
    /// SwingX does not ship with the port, so the interface is reproduced here instead of being faked; the default
    /// implementation <see cref="DefaultColumnControlPopup"/> uses a <see cref="ContextMenuStrip"/> instead of a
    /// <c>JPopupMenu</c>. <c>JComponent</c> becomes <see cref="Control"/> and <c>ComponentOrientation</c> becomes its
    /// left-to-right flag (<see cref="Control.RightToLeft"/>).
    /// </remarks>
    public interface ColumnControlPopup
    {
        /// <summary>Updates the popup's UI to the current look-and-feel (Java <c>updateUI</c>).</summary>
        void UpdateUI();

        /// <summary>Toggles the popup's visibility (Java <c>toggleVisibility</c>).</summary>
        /// <param name="owner">the component the popup is shown for.</param>
        void ToggleVisibility(Control owner);

        /// <summary>Applies the component orientation to the popup (Java <c>applyComponentOrientation</c>).</summary>
        /// <param name="leftToRight">whether the orientation is left-to-right.</param>
        void ApplyComponentOrientation(bool leftToRight);

        /// <summary>Removes all items from the popup (Java <c>removeAll</c>).</summary>
        void RemoveAll();

        /// <summary>Adds the column visibility actions to the popup (Java <c>addVisibilityActionItems</c>).</summary>
        /// <param name="actions">the actions.</param>
        void AddVisibilityActionItems(IReadOnlyList<ColumnVisibilityAction> actions);

        /// <summary>Adds the additional actions to the popup (Java <c>addAdditionalActionItems</c>).</summary>
        /// <param name="actions">the actions.</param>
        void AddAdditionalActionItems(IReadOnlyList<ColumnControlAction> actions);
    }

    /// <summary>
    /// Default <see cref="ColumnControlPopup"/>: a <see cref="ContextMenuStrip"/> whose items are created from the actions
    /// provided by the button. Port of the Java inner class <c>CColumnControlButton.DefaultColumnControlPopup</c>.
    /// </summary>
    /// <remarks>
    /// <para><b>Popup container substitution.</b> Java builds a <c>JPopupMenu</c> around a <c>JScrollPane</c> whose view is
    /// a <c>JPanel</c> with a <c>VerticalLayout</c>, and adds the visibility actions as <c>JCheckBox</c> components and the
    /// additional actions as factory-created buttons. A WinForms <see cref="ContextMenuStrip"/> hosts
    /// <see cref="ToolStripItem"/>s, so the vertical panel and its scroller collapse into the strip's item collection and
    /// the strip's built-in scrolling; the check boxes become <see cref="CCheckBoxMenuItem"/> (checkable menu entries) and
    /// the factory-created buttons become <see cref="CMenuItem"/>s. The Java <c>Box.createVerticalStrut</c> spacing around
    /// the separator has no counterpart (a <see cref="ToolStrip"/> spaces its items itself).</para>
    /// <para><b>Keep-open behaviour.</b> Java's <c>JPopupMenu</c> displays components in its content panel, so clicking a
    /// column's check box does not dismiss it — the user can toggle several columns. A <see cref="ToolStripDropDown"/>
    /// dismisses itself when a menu item is clicked, so the strip's <see cref="ToolStripDropDown.Closing"/> handler cancels
    /// that dismissal for a visibility check box (the port-only "keep open" flag), reproducing the Java behaviour;
    /// additional action entries still close the popup.</para>
    /// <para><b>Toggle handshake.</b> Java relies on the button's <c>"doNotCancelPopup"</c> client property. The port
    /// records when the strip was dismissed by an outside click (<see cref="ToolStripDropDownCloseReason.AppClicked"/>) and
    /// does not immediately reopen on the click the strip has just consumed; a fresh mouse gesture onto the button clears
    /// that state. The residual difference: if the platform delivers the dismissing press to the button, the first press
    /// after the dismissal is ignored instead of reopening the popup (documented).</para>
    /// </remarks>
    public class DefaultColumnControlPopup : ColumnControlPopup
    {
        /// <summary>The button owning this popup (Java's implicit inner-class reference).</summary>
        private readonly CColumnControlButton m_owner;

        /// <summary>The popup menu (Java <c>popupMenu</c>).</summary>
        private ContextMenuStrip? m_popupMenu;

        /// <summary>Port-only: whether the strip was dismissed by an outside click and that press must not reopen it.</summary>
        private bool m_dismissedByAppClick;

        /// <summary>Port-only: whether the item being clicked is a visibility check box that must keep the strip open.</summary>
        private bool m_keepOpenForStateAction;

        /// <summary>Creates the popup for a button (Java's implicit outer reference becomes an explicit argument).</summary>
        /// <param name="owner">the button.</param>
        public DefaultColumnControlPopup(CColumnControlButton owner)
        {
            ArgumentNullException.ThrowIfNull(owner);
            m_owner = owner;
            //	Port-only: a fresh gesture onto the button clears the "dismissed by outside click" state.
            owner.MouseEnter += OnOwnerMouseEnter;
        }

        /// <summary>
        /// Updates the popup's UI to the current look-and-feel: the Java call re-installs the component tree's UI delegates
        /// and the panel background is taken from <c>UIManager</c>; the port applies that colour to the strip (Java
        /// <c>updateUI</c>).
        /// </summary>
        public void UpdateUI()
        {
            var popupMenu = GetPopupMenu();
            //	Java: getPanelMenu().setBackground(UIManager.getColor("MenuItem.background")).
            var background = UIManager.GetColor("MenuItem.background");
            if (background.HasValue)
            {
                popupMenu.BackColor = background.Value;
            }
        }

        /// <summary>
        /// Toggles the popup's visibility, sized and positioned below the owner (Java <c>toggleVisibility</c>).
        /// </summary>
        /// <param name="owner">the component the popup is shown for.</param>
        public void ToggleVisibility(Control owner)
        {
            ArgumentNullException.ThrowIfNull(owner);

            var popupMenu = GetPopupMenu();
            if (popupMenu.Visible)
            {
                popupMenu.Close();
                return;
            }

            //	Port-only handshake: the press that dismissed the strip must not re-open it (see the class remarks).
            if (m_dismissedByAppClick)
            {
                m_dismissedByAppClick = false;
                return;
            }

            if (popupMenu.Items.Count == 0)
            {
                return;
            }

            //	Java: Dimension pSize = table.getParent().getSize(); Dimension size = panel.getPreferredSize();
            //	      if (size.height >= pSize.height) scroller.setPreferredSize(new Dimension(size.width,
            //	      pSize.height - 30)); else scroller.setPreferredSize(size).
            var panelSize = popupMenu.PreferredSize;
            var parentHeight = m_owner.Table.Parent?.Size.Height ?? m_owner.Table.Size.Height;
            var height = panelSize.Height >= parentHeight ? parentHeight - 30 : panelSize.Height;

            //	Java: popupMenu.setPopupSize(new Dimension(scroller width + 20, scroller height - 20)). A ToolStripDropDown
            //	sizes itself, so the computed size becomes its maximum; WinForms rejects negative dimensions (Java would
            //	ignore an empty popup size), hence the clamp.
            popupMenu.MaximumSize = new Size(
                Math.Max(0, panelSize.Width + 20),
                Math.Max(0, height - 20));

            //	Java: int xPos = owner.getComponentOrientation().isLeftToRight() ? buttonSize.width -
            //	      popupMenu.getPreferredSize().width : 0; popupMenu.show(owner, xPos, buttonSize.height).
            var buttonSize = owner.Size;
            var xPos = owner.RightToLeft == System.Windows.Forms.RightToLeft.Yes
                ? 0
                : buttonSize.Width - popupMenu.PreferredSize.Width;
            popupMenu.Show(owner, new Point(xPos, buttonSize.Height));
        }

        /// <summary>Applies the component orientation to the popup (Java <c>applyComponentOrientation</c>).</summary>
        /// <param name="leftToRight">whether the orientation is left-to-right.</param>
        public void ApplyComponentOrientation(bool leftToRight)
            => GetPopupMenu().RightToLeft = leftToRight
                ? System.Windows.Forms.RightToLeft.No
                : System.Windows.Forms.RightToLeft.Yes;

        /// <summary>Removes all items from the popup (Java <c>removeAll</c>).</summary>
        public void RemoveAll() => GetPopupMenu().Items.Clear();

        /// <summary>Adds the column visibility actions as check boxes (Java <c>addVisibilityActionItems</c>).</summary>
        /// <param name="actions">the actions.</param>
        public void AddVisibilityActionItems(IReadOnlyList<ColumnVisibilityAction> actions)
        {
            ArgumentNullException.ThrowIfNull(actions);
            AddItems(actions);
        }

        /// <summary>
        /// Adds the additional actions, preceded by a separator; does nothing when the list is empty (Java
        /// <c>addAdditionalActionItems</c>).
        /// </summary>
        /// <param name="actions">the actions.</param>
        public void AddAdditionalActionItems(IReadOnlyList<ColumnControlAction> actions)
        {
            ArgumentNullException.ThrowIfNull(actions);
            if (actions.Count == 0)
            {
                return;
            }

            AddSeparator();
            AddItems(actions);
        }

        /// <summary>
        /// Creates and adds one item for every enabled action in the list: a check box for a state action, a menu item for
        /// every other action (Java <c>addItems</c> with the <c>ActionContainerFactory</c>).
        /// </summary>
        /// <param name="actions">the actions to add; must not be <see langword="null"/>.</param>
        protected virtual void AddItems(IReadOnlyList<ColumnControlAction> actions)
        {
            foreach (var action in actions)
            {
                if (!action.IsEnabled())
                {
                    continue;
                }

                if (action.IsStateAction())
                {
                    AddItem(CreateCheckBox(action));
                }
                else
                {
                    AddItem(CreateMenuItem(action));
                }
            }
        }

        /// <summary>
        /// Creates the check box for a state action: its check state follows the action and user clicks report back to the
        /// action (Java <c>createCheckBox</c>).
        /// </summary>
        /// <param name="action">the action.</param>
        /// <returns>the check box.</returns>
        private CCheckBoxMenuItem CreateCheckBox(ColumnControlAction action)
        {
            //	Java: new JCheckBox(action) picks up the action's name, enabled state and selection.
            var checkBox = new CCheckBoxMenuItem(action.GetName(), action.IsSelected())
            {
                Enabled = action.IsEnabled(),
            };
            //	A ToolStripMenuItem has no action command; Tag is the port's slot (see RecordInfo.AddMenu).
            checkBox.Tag = action.GetActionCommand();
            checkBox.CheckedChanged += (_, _) =>
            {
                //	Port-only: a visibility toggle keeps the strip open (see the class remarks).
                m_keepOpenForStateAction = true;
                action.ItemStateChanged(checkBox.Checked);
            };
            action.SelectedChanged += (_, e) =>
            {
                if (checkBox.Checked != e.Selected)
                {
                    checkBox.Checked = e.Selected;
                }
            };
            return checkBox;
        }

        /// <summary>
        /// Creates the menu item for a non-state action: the port's substitute for
        /// <c>ActionContainerFactory.createButton(Action)</c> — the menu equivalent of the factory's button.
        /// </summary>
        /// <param name="action">the action.</param>
        /// <returns>the menu item.</returns>
        private CMenuItem CreateMenuItem(ColumnControlAction action)
        {
            var name = action.GetName() ?? string.Empty;
            var icon = action.GetSmallIcon();
            CMenuItem item;
            if (icon is null)
            {
                item = new CMenuItem(name);
            }
            else
            {
                item = new CMenuItem(name, icon);
            }

            item.Enabled = action.IsEnabled();
            item.Tag = action.GetActionCommand();
            item.Click += (_, _) =>
            {
                //	Port-only: a non-state entry dismisses the strip (see OnPopupMenuClosing).
                m_keepOpenForStateAction = false;
                action.ActionPerformed();
            };
            return item;
        }

        /// <summary>
        /// Adds a separator to the popup (Java <c>addSeparator</c>; the Java spacing struts have no counterpart).
        /// </summary>
        protected void AddSeparator() => GetPopupMenu().Items.Add(new ToolStripSeparator());

        /// <summary>Adds an item to the popup (Java <c>addItem</c>).</summary>
        /// <param name="item">the item to add.</param>
        protected void AddItem(ToolStripItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            GetPopupMenu().Items.Add(item);
        }

        /// <summary>
        /// Returns the popup to add the items to, lazily creating it (Java <c>getPopupMenu</c>).
        /// </summary>
        /// <returns>the popup, guaranteed to be not <see langword="null"/>.</returns>
        protected ContextMenuStrip GetPopupMenu()
        {
            if (m_popupMenu is null)
            {
                m_popupMenu = new ContextMenuStrip();
                m_popupMenu.Closed += OnPopupMenuClosed;
                m_popupMenu.Closing += OnPopupMenuClosing;
            }

            return m_popupMenu;
        }

        /// <summary>Clears the dismissed state when a fresh gesture moves onto the owner button (port-only).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        private void OnOwnerMouseEnter(object? sender, EventArgs e)
        {
            _ = sender;
            _ = e;
            m_dismissedByAppClick = false;
        }

        /// <summary>
        /// Records that the strip was dismissed by an outside click (port-only replacement for the Java
        /// <c>doNotCancelPopup</c> handshake).
        /// </summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        private void OnPopupMenuClosed(object? sender, ToolStripDropDownClosedEventArgs e)
        {
            _ = sender;
            if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked)
            {
                m_dismissedByAppClick = true;
            }
        }

        /// <summary>
        /// Keeps the strip open when a visibility check box was clicked (port-only; Java's <c>JPopupMenu</c> panel does not
        /// dismiss itself when a <c>JCheckBox</c> in it is clicked).
        /// </summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        private void OnPopupMenuClosing(object? sender, ToolStripDropDownClosingEventArgs e)
        {
            _ = sender;
            if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked && m_keepOpenForStateAction)
            {
                e.Cancel = true;
                m_keepOpenForStateAction = false;
            }
        }
    }

    /// <summary>
    /// Listener to the table's property changes (Java's anonymous <c>PropertyChangeListener</c> returned by
    /// <c>createTablePropertyChangeListener</c>).
    /// </summary>
    /// <remarks>
    /// Java reacts to the table's <c>columnModel</c> and <c>enabled</c> properties. A <see cref="DataGridView"/> has no
    /// column-model property — the column changes are surfaced by <see cref="DataGridView.ColumnAdded"/>/
    /// <see cref="DataGridView.ColumnRemoved"/>, handled by <see cref="ColumnModelListener"/> — so this listener keeps the
    /// <c>enabled</c> half only.
    /// </remarks>
    protected class TablePropertyChangeListener
    {
        /// <summary>The button to update.</summary>
        private readonly CColumnControlButton m_owner;

        /// <summary>Creates the listener for a button.</summary>
        /// <param name="owner">the button.</param>
        public TablePropertyChangeListener(CColumnControlButton owner) => m_owner = owner;

        /// <summary>Reacts to the table's enabled state (Java <c>"enabled"</c> property change).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        public virtual void EnabledChanged(object? sender, EventArgs e)
        {
            _ = sender;
            _ = e;
            m_owner.UpdateFromTableEnabledChanged();
        }
    }

    /// <summary>
    /// Listener to the table's column model (Java's anonymous <c>TableColumnModelListener</c> returned by
    /// <c>createColumnModelListener</c>).
    /// </summary>
    /// <remarks>
    /// Java reacts to "real" <c>columnAdded</c>/<c>columnRemoved</c> events by repopulating the popup; the port reacts to the
    /// grid's <see cref="DataGridView.ColumnAdded"/>/<see cref="DataGridView.ColumnRemoved"/> events the same way.
    /// <c>columnMoved</c>, <c>columnMarginChanged</c> and <c>columnSelectionChanged</c> have empty bodies in Java and are
    /// kept as empty methods here (not subscribed — see the class remarks).
    /// </remarks>
    protected class ColumnModelListener
    {
        /// <summary>The button to update.</summary>
        private readonly CColumnControlButton m_owner;

        /// <summary>Creates the listener for a button.</summary>
        /// <param name="owner">the button.</param>
        public ColumnModelListener(CColumnControlButton owner) => m_owner = owner;

        /// <summary>Tells the listeners that a column was added to the model (Java <c>columnAdded</c>).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        public virtual void ColumnAdded(object? sender, DataGridViewColumnEventArgs e)
        {
            _ = sender;
            _ = e;
            m_owner.PopulatePopup();
        }

        /// <summary>Tells the listeners that a column was removed from the model (Java <c>columnRemoved</c>).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        public virtual void ColumnRemoved(object? sender, DataGridViewColumnEventArgs e)
        {
            _ = sender;
            _ = e;
            m_owner.PopulatePopup();
        }

        /// <summary>Tells the listeners that a column was repositioned (Java <c>columnMoved</c>; empty body).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        public virtual void ColumnMoved(object? sender, DataGridViewColumnEventArgs e)
        {
            _ = sender;
            _ = e;
        }

        /// <summary>Tells the listeners that a column was moved due to a margin change (Java <c>columnMarginChanged</c>;
        /// empty body).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        public virtual void ColumnMarginChanged(object? sender, EventArgs e)
        {
            _ = sender;
            _ = e;
        }

        /// <summary>Tells the listeners that the selection model of the column model changed (Java
        /// <c>columnSelectionChanged</c>; empty body).</summary>
        /// <param name="sender">the event source.</param>
        /// <param name="e">the event.</param>
        public virtual void ColumnSelectionChanged(object? sender, EventArgs e)
        {
            _ = sender;
            _ = e;
        }
    }
}
