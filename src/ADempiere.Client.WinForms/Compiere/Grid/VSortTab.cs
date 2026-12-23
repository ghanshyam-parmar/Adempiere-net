using Adempiere.Controller;
using Adempiere.Util;
using Compiere.Apps;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Tab to maintain the order/sequence of the records of a table: two lists ("Available" and "Sequence") with add, remove,
/// up and down buttons, double-click migration and cross-list drag and drop. Port of
/// <c>org.compiere.grid.VSortTab</c> (by Jorg Janke; with the contributions of Teo Sarca, Victor Perez and Yamel Senih —
/// FR [ 1779410 ], FR [ 2826406 ], BR [ 93 ], FR [ 990 ]).
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>APanelTab</c>; it delegates the model work to
/// <see cref="SortTabController"/> (the ported MVC controller) and supplies the rows through an anonymous subclass of it.
/// The port keeps the split: the nested <see cref="VSortTabController"/> is the port of that anonymous class.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JList</c> → <see cref="ListBox"/>; <c>DefaultListModel&lt;ListElement&gt;</c> → the nested
/// <see cref="ListElementModel"/>, which keeps the Java model API (<c>addElement</c>/<c>add</c>/<c>removeElement</c>/
/// <c>getElementAt</c>/<c>setElementAt</c>/<c>removeAllElements</c>/<c>elements</c>/<c>size</c>) on the
/// <see cref="ListBox.ObjectCollection"/>. The Java anonymous subclass of <c>DefaultListModel</c> that inserts into
/// <c>noModel</c> in sorted order becomes the model's <c>sortedInsert</c> flag (the same <c>Arrays.sort</c> +
/// <c>binarySearch</c> insertion rule, using <see cref="ListElement"/>'s <see cref="NamePair"/> ordering). The Java
/// <c>add(int, ListElement)</c> override that delegates to <c>addElement</c> is kept verbatim.</item>
/// <item><c>setListData</c>/<c>getSelectedValues()</c>/<c>getSelectedIndices()</c>/<c>setSelectedIndices</c>/
/// <c>setSelectedValue</c>/<c>clearSelection</c>/<c>setSelectionMode</c> → <see cref="ListBox.Items"/>,
/// <see cref="ListBox.SelectedIndices"/>, <see cref="ListBox.SetSelected"/>, <see cref="ListBox.SelectedItem"/>,
/// <see cref="ListBox.ClearSelected"/> and <see cref="ListBox.SelectionMode"/>; Java's
/// <c>MULTIPLE_INTERVAL_SELECTION</c> is <see cref="System.Windows.Forms.SelectionMode.MultiExtended"/>.</item>
/// <item><c>DefaultListCellRenderer</c> (the anonymous renderer that italicises rows whose
/// <see cref="ListElement.IsUpdateable"/> is false and clears their focusability) → an owner-drawn list
/// (<see cref="ListBox.DrawMode"/> = <see cref="System.Windows.Forms.DrawMode.OwnerDrawFixed"/>) whose
/// <see cref="ListBox.DrawItem"/> handler draws the non-updateable rows in an italic font; a WinForms list item has no
/// focusable flag of its own, which is the one part of the Java renderer that has no counterpart.</item>
/// <item><c>GridBagLayout</c>/<c>GridBagConstraints</c> → a <see cref="TableLayoutPanel"/> with four columns and three rows;
/// Java's <c>weightx</c>/<c>weighty</c> of 1 for the two scroll panes become the 50 % row/column styles, the buttons and
/// labels stay auto-sized, and the <c>Insets(4,4,4,4)</c> become the controls' <see cref="Control.Margin"/>.</item>
/// <item><c>JScrollPane</c> → the ported <see cref="CScrollPane"/> around each list; the panes keep their
/// <see cref="Control.Dock"/> fill, as the ported <see cref="CScrollPane"/> documents.</item>
/// <item><c>MouseListener</c>/<c>MouseAdapter</c> (double-click migration) → <see cref="Control.MouseDoubleClick"/> plus
/// <see cref="ListBox.IndexFromPoint"/> for Java's <c>locationToIndex</c> + <c>getCellBounds(...).contains(p)</c> test.</item>
/// <item><c>MouseInputAdapter</c> (the nested <c>DragListener</c> for cross-list drag and drop) → the same nested class
/// ported onto the WinForms drag-and-drop protocol: <c>mousePressed</c> → <see cref="Control.MouseDown"/>,
/// <c>mouseDragged</c> → <see cref="Control.MouseMove"/> starting <see cref="Control.DoDragDrop"/>,
/// <c>mouseReleased</c> → <see cref="Control.DragDrop"/> on the target list (with
/// <see cref="Control.DragEnter"/> accepting the move). Java's custom cursor GIF
/// (<c>images/DragCursor32.gif</c>) is not shipped by the port; <see cref="Cursors.SizeAll"/> is the documented
/// stand-in, set on the list the drag started from (Java called <c>setCursor</c> on the event's component).
/// Java's <c>locationToIndex</c> clamping (the closest row, -1 only for an empty list) is reproduced by
/// <see cref="LocationToIndex"/>.</item>
/// <item><c>Env.getImageIcon("Detail24.gif"/"Parent24.gif"/"Previous24.gif"/"Next24.gif")</c> — the ported
/// <see cref="Env"/> declares no <c>getImageIcon</c>, so the buttons use the client's Font Awesome glyphs
/// (<see cref="AIcon"/>, the same substitution <c>VNumber</c>/<c>ValuePreference</c> use for their GIF icons):
/// <c>New</c> for add, <c>Delete</c> for remove, <c>Previous</c>/<c>Next</c> for up/down. <c>setMargin(new Insets(2,2,2,2))</c>
/// → <see cref="Control.Padding"/>.</item>
/// <item><c>APanel.aSave</c>/<c>APanel.aIgnore</c> are <b>not</b> declared by the ported <see cref="APanel"/> (it keeps its
/// toolbar buttons private and has no action fields), so <see cref="SetIsChanged"/> mirrors the "changed" state in
/// <see cref="m_changed"/> (which <see cref="SaveData"/> uses for Java's <c>!aSave.isEnabled()</c> guard) <b>and</b>
/// best-effort toggles the panel's Save/Ignore actions by walking its control tree (the toolbar buttons are identified by
/// the name/text/tooltip the action gives them). Java also dereferences <c>m_aPanel</c> unguarded in <c>saveData</c>; the
/// port returns when no panel is registered, because the ported panel cannot expose the action that guard read.</item>
/// <item><c>ADialog.error(windowNo, null, "SaveError", info)</c> — the ported
/// <see cref="ADialog.Error(int,IWin32Window?,string?)"/> has no detail-message overload, so the failing names are appended
/// to the message (documented gap of the ported dialog helper).</item>
/// <item><c>SortTabController</c> → <see cref="SortTabController"/> (namespace <c>Adempiere.Controller</c>, ported); its
/// abstract <c>addItem</c> is implemented by the nested <see cref="VSortTabController"/>, because C# has no anonymous
/// classes. <c>Collections.list(model.elements())</c> → <see cref="ListElementModel.ToList"/>.</item>
/// <item><c>log.severe("Unknown source: " + source)</c> and the other logger calls → <see cref="CLogger"/> with
/// <see cref="LogLevel"/>; <c>Msg.getMsg(Env.getCtx(), ...)</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/>.
/// </item>
/// <item>Java's <c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (no Java serialization in .NET); the Java
/// <c>saveData</c>/<c>dispose</c> naming becomes <see cref="SaveData"/>/<see cref="UnregisterPanel"/> as the ported
/// <see cref="APanelTab"/> contract spells them.</item>
/// <item>Java's two <c>for (MouseMotionListener ...) removeMouseMotionListener</c> loops remove the listeners a Swing
/// <c>JList</c> installs for drag-selection; a WinForms <see cref="ListBox"/> installs none, so there is nothing to remove
/// (documented no-op).</item>
/// </list>
/// </remarks>
public class VSortTab : CPanel, APanelTab
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -2133358506913610514L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VSortTab));

    /// <summary>The window number used for the error dialog (Java <c>windowNo</c>).</summary>
    private readonly int windowNo;

    /// <summary>The controller that loads and saves the rows (Java <c>sortTabController</c>).</summary>
    private SortTabController? sortTabController;

    /// <summary>The panel this tab is registered on, or <see langword="null"/> (Java <c>m_aPanel</c>).</summary>
    private APanel? m_aPanel;

    /// <summary>
    /// Whether the tab holds unsaved changes — the port's mirror of Java's <c>m_aPanel.aSave.isEnabled()</c> (see the class
    /// remarks).
    /// </summary>
    private bool m_changed;

    /// <summary>The four-column/three-row layout that replaces the Java <c>GridBagLayout</c> (Java <c>mainLayout</c>).</summary>
    private readonly TableLayoutPanel mainLayout = new();

    /// <summary>The "Available" label (Java <c>noLabel</c>).</summary>
    private readonly CLabel noLabel = new();

    /// <summary>The "Sequence" label (Java <c>yesLabel</c>).</summary>
    private readonly CLabel yesLabel = new();

    /// <summary>The add button (Java <c>bAdd</c>).</summary>
    private readonly CButton bAdd = new();

    /// <summary>The remove button (Java <c>bRemove</c>).</summary>
    private readonly CButton bRemove = new();

    /// <summary>The move-up button (Java <c>bUp</c>).</summary>
    private readonly CButton bUp = new();

    /// <summary>The move-down button (Java <c>bDown</c>).</summary>
    private readonly CButton bDown = new();

    /// <summary>The "not selected" list (Java <c>noList</c>).</summary>
    private readonly ListBox noList = new();

    /// <summary>The "selected/sequenced" list (Java <c>yesList</c>).</summary>
    private readonly ListBox yesList = new();

    /// <summary>The model of the "not selected" list, with sorted insertion (Java <c>noModel</c>).</summary>
    private readonly ListElementModel noModel;

    /// <summary>The model of the "selected" list (Java <c>yesModel</c>).</summary>
    private readonly ListElementModel yesModel;

    /// <summary>The scroll pane around the "not selected" list (Java <c>noPane</c>).</summary>
    private readonly CScrollPane noPane;

    /// <summary>The scroll pane around the "selected" list (Java <c>yesPane</c>).</summary>
    private readonly CScrollPane yesPane;

    /// <summary>
    /// Overload constructor without a parent column (Java
    /// <c>VSortTab(int windowNo, int tableId, int columnSortOrderId, int columnSortYesNoId)</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="tableId">the table whose rows are ordered.</param>
    /// <param name="columnSortOrderId">the sort-order column.</param>
    /// <param name="columnSortYesNoId">the optional Yes/No column, or 0.</param>
    public VSortTab(int windowNo, int tableId, int columnSortOrderId, int columnSortYesNoId)
        : this(windowNo, tableId, columnSortOrderId, columnSortYesNoId, 0)
    {
    }

    /// <summary>
    /// Tab order constructor (Java <c>VSortTab(int windowNo, int tableId, int columnSortOrderId, int columnSortYesNoId,
    /// int parentColumnId)</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="tableId">the table whose rows are ordered.</param>
    /// <param name="columnSortOrderId">the sort-order column.</param>
    /// <param name="columnSortYesNoId">the optional Yes/No column, or 0.</param>
    /// <param name="parentColumnId">the optional parent column, or 0 (FR [ 2826406 ]).</param>
    public VSortTab(int windowNo, int tableId, int columnSortOrderId, int columnSortYesNoId, int parentColumnId)
    {
        log.Config("SortOrder=" + columnSortOrderId + ", SortYesNo=" + columnSortYesNoId);
        this.windowNo = windowNo;

        //	The models are created before the controller, as Java's field initialisers ran before its constructor body.
        noModel = new ListElementModel(noList, sortedInsert: true);
        yesModel = new ListElementModel(yesList, sortedInsert: false);
        noPane = new CScrollPane(noList);
        yesPane = new CScrollPane(yesList);

        try
        {
            sortTabController = new VSortTabController(this, windowNo, tableId, columnSortOrderId, columnSortYesNoId,
                parentColumnId);
            JbInit();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        //	Java: setLayout(mainLayout) — a TableLayoutPanel replaces the GridBagLayout.
        mainLayout.Dock = DockStyle.Fill;
        mainLayout.ColumnCount = 4;
        mainLayout.RowCount = 3;
        _ = mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _ = mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _ = mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _ = mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _ = mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _ = mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _ = mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        Controls.Add(mainLayout);

        noLabel.Text = Msg.GetMsg(Env.GetCtx(), "Available");
        yesLabel.Text = Msg.GetMsg(Env.GetCtx(), "Sequence");

        //	Java removes the mouse-motion listeners Swing's JList installs for drag-selection; a WinForms ListBox has none.

        //	Double-click migrates the row to the other list (Java's MouseAdapter on clickCount > 1).
        noList.MouseDoubleClick += OnListMouseDoubleClick;
        yesList.MouseDoubleClick += OnListMouseDoubleClick;

        //	Cell renderer: the non-updateable rows are italic (Java's DefaultListCellRenderer).
        ConfigureList(noList);
        ConfigureList(yesList);

        //	Add/Remove buttons (Java: actionListener → migrateValueAcrossLists).
        bAdd.Image = AIcon.GetIcon(AIcon.New, AIcon.LargeIconSize);
        bAdd.Padding = new Padding(2);
        bAdd.Click += OnAddClick;

        bRemove.Image = AIcon.GetIcon(AIcon.Delete, AIcon.LargeIconSize);
        bRemove.Padding = new Padding(2);
        bRemove.Click += OnRemoveClick;

        //	Cross-list drag and drop (Java: the nested DragListener).
        var crossListMouseListener = new DragListener(this, noList, yesList, noModel, yesModel);
        crossListMouseListener.Attach(noList);
        crossListMouseListener.Attach(yesList);

        //	Up/Down buttons (Java: actionListener → migrateValueWithinYesList).
        bUp.Image = AIcon.GetIcon(AIcon.Previous, AIcon.LargeIconSize);
        bUp.Padding = new Padding(2);
        bUp.Click += OnUpClick;

        bDown.Image = AIcon.GetIcon(AIcon.Next, AIcon.LargeIconSize);
        bDown.Padding = new Padding(2);
        bDown.Click += OnDownClick;

        //	Java's MouseMotionAdapter on the yes list calls migrateValueWithinYesList with the list as source, whose branch is
        //	empty (the reordering is done by the drag listener), so the handler is kept for parity and does nothing.
        yesList.MouseMove += OnYesListMouseMove;

        //	Yamel Senih, 2015-11-13 — maximize the panel when the window is resized.
        noList.SelectionMode = SelectionMode.MultiExtended;
        yesList.SelectionMode = SelectionMode.MultiExtended;

        //	GridBagConstraints equivalents: labels on the first row (Java Insets(0,0,0,0)), the two panes spanning the two
        //	content rows and the buttons in the middle/trailing columns (Java Insets(4,4,4,4) → Margin).
        noLabel.Margin = Padding.Empty;
        yesLabel.Margin = Padding.Empty;
        noPane.Margin = new Padding(4);
        yesPane.Margin = new Padding(4);
        bAdd.Margin = new Padding(4);
        bRemove.Margin = new Padding(4);
        bUp.Margin = new Padding(4);
        bDown.Margin = new Padding(4);

        noPane.Dock = DockStyle.Fill;
        yesPane.Dock = DockStyle.Fill;
        noList.Dock = DockStyle.Fill;
        yesList.Dock = DockStyle.Fill;

        mainLayout.Controls.Add(noLabel, 0, 0);
        mainLayout.Controls.Add(yesLabel, 2, 0);
        mainLayout.Controls.Add(noPane, 0, 1);
        mainLayout.SetRowSpan(noPane, 2);
        mainLayout.Controls.Add(yesPane, 2, 1);
        mainLayout.SetRowSpan(yesPane, 2);
        mainLayout.Controls.Add(bAdd, 1, 1);
        mainLayout.Controls.Add(bRemove, 1, 2);
        mainLayout.Controls.Add(bUp, 3, 1);
        mainLayout.Controls.Add(bDown, 3, 2);
    }

    /// <summary>
    /// Configures one list for the ported cell renderer and drag and drop (Java's <c>setCellRenderer</c>/<c>addMouseListener</c>
    /// pair).
    /// </summary>
    /// <param name="list">the list.</param>
    private static void ConfigureList(ListBox list)
    {
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = Math.Max(12, list.Font.Height + 2);
        list.DrawItem += OnListDrawItem;
        list.IntegralHeight = false;
        list.AllowDrop = true;
    }

    /// <summary>
    /// Draws one list row, italicising the rows that may not be updated (Java's anonymous <c>DefaultListCellRenderer</c>).
    /// </summary>
    /// <param name="sender">the list.</param>
    /// <param name="e">the draw event.</param>
    private static void OnListDrawItem(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ListBox list || e.Index < 0 || e.Index >= list.Items.Count)
        {
            return;
        }

        e.DrawBackground();

        var value = list.Items[e.Index];
        //	No per-class style: every row is drawn with the theme font (the theme is installed on the list), including rows the
        //	role may not update, which Java rendered italic.
        var font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();

        var bounds = new Rectangle(e.Bounds.X + 2, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 2), e.Bounds.Height);
        TextRenderer.DrawText(
            e.Graphics,
            value?.ToString() ?? string.Empty,
            font,
            bounds,
            e.ForeColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

    }

    /// <summary>
    /// Loads the rows through the controller and resets the change state (Java <c>APanelTab.loadData</c>).
    /// </summary>
    public void LoadData()
    {
        yesModel.RemoveAllElements();
        noModel.RemoveAllElements();
        sortTabController?.LoadData();
        //
        SetIsChanged(false);
        var readWrite = sortTabController?.IsReadWrite() ?? false;
        bAdd.Enabled = readWrite;
        bRemove.Enabled = readWrite;
        bUp.Enabled = readWrite;
        bDown.Enabled = readWrite;
        yesList.Enabled = readWrite;
        noList.Enabled = readWrite;
    }

    /// <summary>
    /// Sets the tab change status and tells the owning panel (Java <c>setIsChanged</c>, which set
    /// <c>m_aPanel.aSave/aIgnore</c> — see the class remarks).
    /// </summary>
    /// <param name="value">whether the tab holds changes.</param>
    private void SetIsChanged(bool value)
    {
        m_changed = value;
        if (m_aPanel is null)
        {
            return;
        }

        SetPanelActionEnabled(m_aPanel, "Save", value);
        SetPanelActionEnabled(m_aPanel, "Ignore", value);
    }

    /// <summary>
    /// Migrates the selected rows between the two lists (Java <c>migrateValueAcrossLists</c>).
    /// </summary>
    /// <param name="source">the button or list that asked for the migration.</param>
    private void MigrateValueAcrossLists(object? source)
    {
        var fromNoList = ReferenceEquals(source, bAdd) || ReferenceEquals(source, noList);
        var sourceList = fromNoList ? noList : yesList;
        var sourceModel = fromNoList ? noModel : yesModel;
        var targetList = fromNoList ? yesList : noList;
        var targetModel = fromNoList ? yesModel : noModel;

        //	Java: getSelectedValuesList() — the values are snapshotted before the model changes.
        var selObjects = sourceList.SelectedIndices.Cast<int>()
            .Select(sourceModel.GetElementAt)
            .ToArray();

        foreach (var itemSelected in selObjects)
        {
            if (itemSelected is null || !itemSelected.IsUpdateable())
            {
                continue;
            }

            sourceModel.RemoveElement(itemSelected);
            targetModel.AddElement(itemSelected);
            targetList.SelectedItem = itemSelected;

            //	Enable explicit save.
            SetIsChanged(true);
        }
    }

    /// <summary>
    /// Moves the selected rows of the "Sequence" list up or down (Java <c>migrateValueWithinYesList</c>).
    /// </summary>
    /// <param name="source">the button or list that asked for the move.</param>
    private void MigrateValueWithinYesList(object? source)
    {
        var indices = yesList.SelectedIndices.Cast<int>().ToArray();
        var length = indices.Length;
        if (length == 0)
        {
            return;
        }

        var selObjects = new ListElement[length];
        for (var i = 0; i < length; i++)
        {
            selObjects[i] = yesModel.GetElementAt(indices[i]);
        }

        var change = false;
        if (ReferenceEquals(source, bUp))
        {
            for (var i = 0; i < length; i++)
            {
                var selObject = selObjects[i];
                var index = indices[i];
                if (index == 0)
                {
                    break;
                }

                var newObject = yesModel.GetElementAt(index - 1);
                if (!selObject.IsUpdateable() || !newObject.IsUpdateable())
                {
                    break;
                }

                yesModel.SetElementAt(newObject, index);
                yesModel.SetElementAt(selObject, index - 1);
                indices[i] = index - 1;
                change = true;
            }
        }

        //	Down
        else if (ReferenceEquals(source, bDown))
        {
            for (var i = length - 1; i >= 0; i--)
            {
                var selObject = selObjects[i];
                var index = indices[i];
                if (index >= yesModel.Size - 1)
                {
                    break;
                }

                var newObject = yesModel.GetElementAt(index + 1);
                if (!selObject.IsUpdateable() || !newObject.IsUpdateable())
                {
                    break;
                }

                yesModel.SetElementAt(newObject, index);
                yesModel.SetElementAt(selObject, index + 1);
                yesList.SelectedIndex = index + 1;
                indices[i] = index + 1;
                change = true;
            }
        }

        //	Drag inside the yes list — see the drag listener's drop handling (Java's comment).
        else if (ReferenceEquals(source, yesList))
        {
        }
        else
        {
            log.Severe("Unknown source: " + source);
        }

        if (change)
        {
            SetSelectedIndices(yesList, indices);
            SetIsChanged(true);
        }
    }

    /// <summary>
    /// Registers the owning application panel (Java <c>registerAPanel</c>).
    /// </summary>
    /// <param name="panel">the panel.</param>
    public void RegisterAPanel(APanel panel) => m_aPanel = panel;

    /// <summary>
    /// Saves the order through the controller (Java <c>APanelTab.saveData</c>).
    /// </summary>
    public void SaveData()
    {
        //	Java: if (!m_aPanel.aSave.isEnabled()) return; — the ported APanel has no such action (see the class remarks).
        if (!m_changed)
        {
            return;
        }

        log.Fine("");
        var info = sortTabController?.SaveData(noModel.ToList(), yesModel.ToList());
        if (info is null)
        {
            SetIsChanged(false);
        }
        else
        {
            //	Java: ADialog.error(windowNo, null, "SaveError", info) — no detail-message overload in the ported ADialog.
            ADialog.Error(windowNo, null, Msg.GetMsg(Env.GetCtx(), "SaveError") + ": " + info);
        }
    }

    /// <summary>
    /// Saves the pending change and forgets the owning panel (Java <c>unregisterPanel</c>).
    /// </summary>
    public void UnregisterPanel()
    {
        SaveData();
        m_aPanel = null;
    }

    /// <summary>Adds a row to the list its <see cref="ListElement.IsYes"/> selects (Java's anonymous controller's
    /// <c>addItem</c>).</summary>
    /// <param name="item">the row.</param>
    private void AddItem(ListElement item)
    {
        if (item.IsYes())
        {
            yesModel.AddElement(item);
        }
        else
        {
            noModel.AddElement(item);
        }
    }

    /// <summary>Selects exactly the given indices in a list (Java <c>JList.setSelectedIndices</c>).</summary>
    /// <param name="list">the list.</param>
    /// <param name="indices">the indices.</param>
    private static void SetSelectedIndices(ListBox list, int[] indices)
    {
        list.ClearSelected();
        foreach (var index in indices)
        {
            if (index >= 0 && index < list.Items.Count)
            {
                list.SetSelected(index, true);
            }
        }
    }

    /// <summary>
    /// Enables or disables the panel actions with the given action name (the local substitute for the missing
    /// <c>APanel.aSave</c>/<c>APanel.aIgnore</c> fields: the ported panel only keeps the toolbar items, which the actions name).
    /// </summary>
    /// <param name="parent">the control to search.</param>
    /// <param name="action">the action name (<c>Save</c>/<c>Ignore</c>).</param>
    /// <param name="enabled">the state.</param>
    private static void SetPanelActionEnabled(Control parent, string action, bool enabled)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is ToolStrip strip)
            {
                foreach (ToolStripItem item in strip.Items)
                {
                    if (string.Equals(item.Name, action, StringComparison.Ordinal)
                        || string.Equals(item.Text, action, StringComparison.Ordinal)
                        || string.Equals(item.ToolTipText, action, StringComparison.Ordinal)
                        || string.Equals(item.AccessibleName, action, StringComparison.Ordinal))
                    {
                        item.Enabled = enabled;
                    }
                }
            }
            else if (string.Equals(child.Name, action, StringComparison.Ordinal))
            {
                child.Enabled = enabled;
            }

            SetPanelActionEnabled(child, action, enabled);
        }
    }

    /// <summary>Returns the index of the row closest to a point, -1 only for an empty list (Java <c>locationToIndex</c>).</summary>
    /// <param name="list">the list.</param>
    /// <param name="point">the point in the list's coordinates.</param>
    /// <returns>the index, or -1.</returns>
    private static int LocationToIndex(ListBox list, Point point)
    {
        if (list.Items.Count == 0)
        {
            return -1;
        }

        var index = list.IndexFromPoint(point);
        if (index >= 0)
        {
            return index;
        }

        //	Java's locationToIndex returns the closest row, not -1, for a point past the content.
        return point.Y <= 0 ? 0 : list.Items.Count - 1;
    }

    /// <summary>Migrates the double-clicked row to the other list (Java's double-click <c>MouseAdapter</c>).</summary>
    /// <param name="sender">the list.</param>
    /// <param name="e">the mouse event.</param>
    private void OnListMouseDoubleClick(object? sender, MouseEventArgs e)
    {
        if (sender is not ListBox list)
        {
            return;
        }

        var index = list.IndexFromPoint(e.Location);
        if (index > -1)
        {
            MigrateValueAcrossLists(list);
        }
    }

    /// <summary>Adds the selected rows of the "Available" list to the "Sequence" list (Java <c>bAdd</c> action).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnAddClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        MigrateValueAcrossLists(bAdd);
    }

    /// <summary>Removes the selected rows of the "Sequence" list back to "Available" (Java <c>bRemove</c> action).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnRemoveClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        MigrateValueAcrossLists(bRemove);
    }

    /// <summary>Moves the selected rows of the "Sequence" list up (Java <c>bUp</c> action).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnUpClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        MigrateValueWithinYesList(bUp);
    }

    /// <summary>Moves the selected rows of the "Sequence" list down (Java <c>bDown</c> action).</summary>
    /// <param name="sender">the button.</param>
    /// <param name="e">the event arguments.</param>
    private void OnDownClick(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        MigrateValueWithinYesList(bDown);
    }

    /// <summary>
    /// The Java <c>yesListMouseMotionListener.mouseDragged</c> callback: it calls
    /// <see cref="MigrateValueWithinYesList"/> with the list as source, whose branch is intentionally empty (the reordering
    /// is done by the drag listener). Kept for parity, so the call happens and does nothing.
    /// </summary>
    /// <param name="sender">the list.</param>
    /// <param name="e">the mouse event.</param>
    private void OnYesListMouseMove(object? sender, MouseEventArgs e)
    {
        _ = sender;
        _ = e;
        MigrateValueWithinYesList(yesList);
    }

    /// <summary>
    /// Controller of the sort tab: the port of the anonymous <see cref="SortTabController"/> subclass in the Java
    /// constructor, which routes each loaded row into the list its Yes/No flag selects.
    /// </summary>
    private sealed class VSortTabController : SortTabController
    {
        /// <summary>The tab that owns the lists (Java's enclosing instance).</summary>
        private readonly VSortTab m_view;

        /// <summary>Creates the controller for a tab (Java's anonymous class constructor).</summary>
        /// <param name="view">the owning tab.</param>
        /// <param name="windowNo">the window number.</param>
        /// <param name="tableId">the table id.</param>
        /// <param name="columnSortOrderId">the sort-order column id.</param>
        /// <param name="columnSortYesNoId">the optional Yes/No column id.</param>
        /// <param name="parentColumnId">the optional parent column id.</param>
        internal VSortTabController(VSortTab view, int windowNo, int tableId, int columnSortOrderId, int columnSortYesNoId,
            int parentColumnId)
            : base(windowNo, tableId, columnSortOrderId, columnSortYesNoId, parentColumnId) => m_view = view;

        /// <inheritdoc />
        public override void AddItem(ListElement item) => m_view.AddItem(item);
    }

    /// <summary>
    /// Model of one list, keeping the Java <c>DefaultListModel</c> API on the WinForms
    /// <see cref="ListBox.ObjectCollection"/> (see the class remarks). The "Available" model inserts in sorted order, which
    /// is the Java anonymous subclass's override; the "Sequence" model appends.
    /// </summary>
    private sealed class ListElementModel
    {
        /// <summary>The list this model is the model of (Java's owning <c>JList</c>).</summary>
        private readonly ListBox m_listBox;

        /// <summary>Whether <see cref="AddElement"/> keeps the rows sorted (the Java <c>noModel</c> override).</summary>
        private readonly bool m_sortedInsert;

        /// <summary>Creates the model for a list.</summary>
        /// <param name="listBox">the list.</param>
        /// <param name="sortedInsert">whether new rows are inserted in sorted order.</param>
        internal ListElementModel(ListBox listBox, bool sortedInsert)
        {
            m_listBox = listBox;
            m_sortedInsert = sortedInsert;
        }

        /// <summary>The number of rows (Java <c>DefaultListModel.size</c>).</summary>
        internal int Size => m_listBox.Items.Count;

        /// <summary>Returns the row at an index (Java <c>getElementAt</c>).</summary>
        /// <param name="index">the index.</param>
        /// <returns>the row.</returns>
        internal ListElement GetElementAt(int index) => (ListElement)m_listBox.Items[index]!;

        /// <summary>
        /// Adds a row: appended, or inserted in sorted order (Java <c>DefaultListModel.addElement</c> and the
        /// <c>noModel</c> override that sorts, binary-searches and inserts).
        /// </summary>
        /// <param name="obj">the row.</param>
        internal void AddElement(ListElement obj)
        {
            if (!m_sortedInsert)
            {
                _ = m_listBox.Items.Add(obj);
                return;
            }

            //	Java: Object[] elements = toArray(); Arrays.sort(elements);
            //	      int index = Arrays.binarySearch(elements, obj); if (index < 0) index = -1*index - 1;
            //	      if (index > elements.length) super.addElement(obj); else super.add(index, obj);
            var index = SortedInsertIndex(obj);
            m_listBox.Items.Insert(index, obj);
        }

        /// <summary>
        /// Adds a row at an index; the sorted model ignores the index, exactly as Java's <c>noModel.add(int, ...)</c>
        /// delegates to <c>addElement</c>.
        /// </summary>
        /// <param name="index">the index.</param>
        /// <param name="obj">the row.</param>
        internal void Add(int index, ListElement obj)
        {
            if (m_sortedInsert)
            {
                AddElement(obj);
                return;
            }

            var position = Math.Clamp(index, 0, m_listBox.Items.Count);
            m_listBox.Items.Insert(position, obj);
        }

        /// <summary>Removes the first occurrence of a row (Java <c>DefaultListModel.removeElement</c>).</summary>
        /// <param name="obj">the row.</param>
        internal void RemoveElement(ListElement obj)
        {
            var index = m_listBox.Items.IndexOf(obj);
            if (index >= 0)
            {
                m_listBox.Items.RemoveAt(index);
            }
        }

        /// <summary>Replaces the row at an index (Java <c>DefaultListModel.setElementAt</c>).</summary>
        /// <param name="obj">the row.</param>
        /// <param name="index">the index.</param>
        internal void SetElementAt(ListElement obj, int index)
        {
            if (index < 0 || index >= m_listBox.Items.Count)
            {
                return;
            }

            m_listBox.Items[index] = obj;
        }

        /// <summary>Removes every row (Java <c>DefaultListModel.removeAllElements</c>).</summary>
        internal void RemoveAllElements() => m_listBox.Items.Clear();

        /// <summary>The rows in list order (Java <c>elements()</c> through <c>Collections.list</c>).</summary>
        /// <returns>the rows.</returns>
        internal List<ListElement> ToList() => m_listBox.Items.Cast<ListElement>().ToList();

        /// <summary>
        /// The insertion index Java's <c>Arrays.sort</c> + <c>Arrays.binarySearch</c> pair produced, using the
        /// <see cref="NamePair"/> ordering the rows already have (<see cref="NamePair.CompareTo"/>).
        /// </summary>
        /// <param name="obj">the row.</param>
        /// <returns>the insertion index.</returns>
        private int SortedInsertIndex(ListElement obj)
        {
            var low = 0;
            var high = m_listBox.Items.Count - 1;
            while (low <= high)
            {
                var middle = low + ((high - low) / 2);
                var other = m_listBox.Items[middle];
                var comparison = obj.CompareTo(other);
                if (comparison == 0)
                {
                    //	Java's binarySearch found the value and inserted at that position.
                    return middle;
                }

                if (comparison < 0)
                {
                    high = middle - 1;
                }
                else
                {
                    low = middle + 1;
                }
            }

            return low;
        }
    }

    /// <summary>
    /// Drag listener that moves a row between the two lists (port of the Java nested class
    /// <c>VSortTab.DragListener</c>, a <c>MouseInputAdapter</c>).
    /// </summary>
    /// <remarks>
    /// Java's <c>mousePressed</c>/<c>mouseDragged</c>/<c>mouseReleased</c> become the WinForms drag-and-drop protocol:
    /// <see cref="MouseDown"/> records the start list/model/row and clears the other list's selection,
    /// <see cref="MouseMove"/> starts <see cref="Control.DoDragDrop"/>, <see cref="DragEnter"/> accepts the move and
    /// <see cref="DragDrop"/> performs the model change Java's <c>mouseReleased</c> performed. Java's
    /// <c>setCursor(customCursor)</c> (a custom GIF cursor) is the documented <see cref="Cursors.SizeAll"/> stand-in.
    /// </remarks>
    private sealed class DragListener
    {
        /// <summary>The owning tab (Java's enclosing instance, used for <c>setIsChanged</c>).</summary>
        private readonly VSortTab m_owner;

        /// <summary>The "not selected" list (Java's enclosing <c>noList</c>).</summary>
        private readonly ListBox m_noList;

        /// <summary>The "selected" list (Java's enclosing <c>yesList</c>).</summary>
        private readonly ListBox m_yesList;

        /// <summary>The "not selected" model (Java's enclosing <c>noModel</c>).</summary>
        private readonly ListElementModel m_noModel;

        /// <summary>The "selected" model (Java's enclosing <c>yesModel</c>).</summary>
        private readonly ListElementModel m_yesModel;

        /// <summary>Name of the Java custom cursor resource (Java <c>cursorName</c>); the port does not ship it.</summary>
        private const string CursorName = "/org/compiere/images/DragCursor32.gif";

        /// <summary>The drag cursor (Java <c>customCursor</c>).</summary>
        private static readonly Cursor CustomCursor = Cursors.SizeAll;

        /// <summary>The list the drag started in (Java <c>startList</c>).</summary>
        private ListBox? m_startList;

        /// <summary>The model the drag started in (Java <c>startModel</c>).</summary>
        private ListElementModel? m_startModel;

        /// <summary>The dragged row (Java <c>selObject</c>).</summary>
        private ListElement? m_selObject;

        /// <summary>Whether the mouse moved while the button was down (Java <c>moved</c>).</summary>
        private bool m_moved;

        /// <summary>Whether <see cref="Control.DoDragDrop"/> is running (the port's guard against re-entry).</summary>
        private bool m_dragging;

        /// <summary>Creates the listener for the two lists and their models.</summary>
        /// <param name="owner">the owning tab.</param>
        /// <param name="noList">the "not selected" list.</param>
        /// <param name="yesList">the "selected" list.</param>
        /// <param name="noModel">the "not selected" model.</param>
        /// <param name="yesModel">the "selected" model.</param>
        internal DragListener(VSortTab owner, ListBox noList, ListBox yesList, ListElementModel noModel,
            ListElementModel yesModel)
        {
            m_owner = owner;
            m_noList = noList;
            m_yesList = yesList;
            m_noModel = noModel;
            m_yesModel = yesModel;

            //	Java: loads the custom cursor from the class's resource path (absent in the port — see the remarks).
            _ = CursorName;
        }

        /// <summary>Subscribes the listener to a list (Java <c>addMouseListener</c>/<c>addMouseMotionListener</c>).</summary>
        /// <param name="list">the list.</param>
        internal void Attach(ListBox list)
        {
            list.MouseDown += MouseDown;
            list.MouseMove += MouseMove;
            list.DragEnter += DragEnter;
            list.DragDrop += DragDrop;
        }

        /// <summary>
        /// Records the drag's start list, model and row, and clears the other list's selection (Java <c>mousePressed</c>).
        /// </summary>
        /// <param name="sender">the list.</param>
        /// <param name="e">the mouse event.</param>
        private void MouseDown(object? sender, MouseEventArgs e)
        {
            if (sender is not ListBox list)
            {
                return;
            }

            var index = list.IndexFromPoint(e.Location);
            if (index > -1)
            {
                m_startList = list;
                m_startModel = ReferenceEquals(list, m_noList) ? m_noModel : m_yesModel;
                m_selObject = list.Items[index] as ListElement;
            }

            if (ReferenceEquals(list, m_noList))
            {
                m_yesList.ClearSelected();
            }
            else
            {
                m_noList.ClearSelected();
            }

            m_moved = false;
        }

        /// <summary>
        /// Starts the drag once the mouse moved with the button down (Java <c>mouseDragged</c>).
        /// </summary>
        /// <param name="sender">the list.</param>
        /// <param name="e">the mouse event.</param>
        private void MouseMove(object? sender, MouseEventArgs e)
        {
            if (m_selObject is null || !m_selObject.IsUpdateable())
            {
                m_moved = false;
                return;
            }

            if (e.Button != MouseButtons.Left)
            {
                //	Java's mouseReleased resets the state after the button is released outside a drop target.
                if (!m_dragging)
                {
                    Reset();
                }

                return;
            }

            m_moved = true;
            if (sender is ListBox list)
            {
                SetCursor(list, CustomCursor);
            }

            if (!m_dragging && m_startList is not null)
            {
                m_dragging = true;
                try
                {
                    _ = m_startList.DoDragDrop(m_selObject, DragDropEffects.Move);
                }
                finally
                {
                    m_dragging = false;
                }
            }
        }

        /// <summary>Accepts the dragged row (the port's replacement for the Java drop checks).</summary>
        /// <param name="sender">the list.</param>
        /// <param name="e">the drag event.</param>
        private void DragEnter(object? sender, DragEventArgs e) => e.Effect = DragDropEffects.Move;

        /// <summary>
        /// Moves the dragged row into the target list (Java <c>mouseReleased</c>).
        /// </summary>
        /// <param name="sender">the list the row is dropped on.</param>
        /// <param name="e">the drag event.</param>
        private void DragDrop(object? sender, DragEventArgs e)
        {
            if (m_startModel is null || m_selObject is null || !m_moved || sender is not ListBox endList)
            {
                Reset();
                return;
            }

            //	Java: a drop inside the noList while dragging from the noList is a move within noList, which does nothing.
            if (ReferenceEquals(endList, m_noList) && ReferenceEquals(m_startList, m_noList))
            {
                Reset();
                return;
            }

            var endModel = ReferenceEquals(endList, m_noList) ? m_noModel : m_yesModel;
            var point = endList.PointToClient(new Point(e.X, e.Y));
            var index = LocationToIndex(endList, point);
            if (index > -1)
            {
                m_startModel.RemoveElement(m_selObject);
                endModel.Add(index, m_selObject);

                m_startList?.ClearSelected();
                endList.ClearSelected();
                endList.SelectedItem = m_selObject;

                m_owner.SetIsChanged(true);
            }

            Reset();
        }

        /// <summary>
        /// Clears the drag state and restores the default cursor (Java's <c>mouseReleased</c> epilogue).
        /// </summary>
        private void Reset()
        {
            SetCursor(m_startList, Cursors.Default);
            SetCursor(m_noList, Cursors.Default);
            SetCursor(m_yesList, Cursors.Default);
            m_startList = null;
            m_startModel = null;
            m_selObject = null;
            m_moved = false;
        }

        /// <summary>Sets a list's cursor (Java's <c>setCursor</c> on the event's component).</summary>
        /// <param name="list">the list, or <see langword="null"/>.</param>
        /// <param name="cursor">the cursor.</param>
        private static void SetCursor(ListBox? list, Cursor cursor)
        {
            if (list is not null && !ReferenceEquals(list.Cursor, cursor))
            {
                list.Cursor = cursor;
            }
        }
    }
}
