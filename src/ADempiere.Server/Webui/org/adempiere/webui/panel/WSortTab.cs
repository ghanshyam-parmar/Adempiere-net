using Adempiere.Controller;
using Adempiere.Util;
using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.WSortTab</c> (Java 577 lines): the tab that maintains the Order/Sequence of a
/// table. Two list boxes (Available / Sequence) fed by the shared <see cref="SortTabController"/> let the user add /
/// remove / move entries and drag items across lists; saving writes the sequence through the controller.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ZK listeners (double-click, click, onDrop) are exposed through the ported component listener lists and the
/// <see cref="onEvent"/>, <see cref="migrateValueAcrossLists"/> and
/// <see cref="migrateValueWithinYesList"/> entry points (the port has no ZK event bus; the anonymous listener adapters
/// are the nested classes below).</item>
/// <item><c>org.zkoss.zhtml.Span</c> → the ported <see cref="Component.Span"/>; <c>AuFocus</c>/<c>Clients.response</c>
/// (browser focus) has no counterpart and is omitted (the selected index/state is set as in Java).</item>
/// <item>The <c>SimpleListModel</c> anonymous subclass overriding <c>addElement</c> (sorted insert) is the nested
/// <see cref="NoListModel"/>; the <c>SortTabController</c> anonymous subclass overriding <c>addItem</c> is the nested
/// <see cref="WebSortTabController"/>.</item>
/// </list>
/// </remarks>
public class WSortTab : Component.Panel, IADTabPanel
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = 4289328613547509587L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WSortTab));

    /// <summary>The window number (Java <c>windowNo</c>).</summary>
    public int windowNo { get; }

    /// <summary>Java <c>sortTabController</c>.</summary>
    private SortTabController? sortTabController;

    /// <summary>Java <c>adWindowPanel</c>.</summary>
    private AbstractADWindowPanel? adWindowPanel;

    //  UI variables
    /// <summary>Java <c>noLabel</c>.</summary>
    private readonly Label noLabel = new();

    /// <summary>Java <c>yesLabel</c>.</summary>
    private readonly Label yesLabel = new();

    /// <summary>Java <c>bAdd</c>.</summary>
    private readonly Button bAdd = new();

    /// <summary>Java <c>bRemove</c>.</summary>
    private readonly Button bRemove = new();

    /// <summary>Java <c>bUp</c>.</summary>
    private readonly Button bUp = new();

    /// <summary>Java <c>bDown</c>.</summary>
    private readonly Button bDown = new();

    /// <summary>Java <c>globalToolbar</c>.</summary>
    private CWindowToolbar? globalToolbar;

    /// <summary>Java <c>isEmbedded</c>.</summary>
    private bool m_isEmbedded;

    /// <summary>Java <c>noModel</c> (sorted-insert list model).</summary>
    private readonly SimpleListModel noModel = new NoListModel();

    /// <summary>Java <c>yesModel</c>.</summary>
    private readonly SimpleListModel yesModel = new();

    /// <summary>Java <c>noList</c> (Available).</summary>
    public Listbox noList { get; } = new();

    /// <summary>Java <c>yesList</c> (Sequence).</summary>
    public Listbox yesList { get; } = new();

    /// <summary>The grid tab (Java <c>gridTab</c>).</summary>
    public GridTab? GridTab { get; }

    /// <summary>Java <c>uiCreated</c>.</summary>
    private bool uiCreated;

    /// <summary>The title (port compatibility; Java <c>getTitle()</c> returns the grid tab name).</summary>
    public string? Title { get; set; }

    /// <summary>Java <c>isChanged</c> flag (set by <see cref="setIsChanged"/>).</summary>
    public bool isChanged { get; private set; }

    /// <summary>Java ctor <c>WSortTab(int WindowNo, GridTab gridTab)</c>.</summary>
    public WSortTab(int windowNo, GridTab gridTab)
    {
        log.Config("SortOrder=" + gridTab.GetAD_ColumnSortOrder_ID() + ", SortYesNo="
            + gridTab.GetAD_ColumnSortYesNo_ID());
        this.windowNo = windowNo;
        this.GridTab = gridTab;
        setHeight("100%");
    }  //  VSortTab

    /// <summary>Java <c>init()</c>: the Available/Sequence labels, list boxes, add/remove/up/down buttons, list heads
    /// and the spans.</summary>
    private void init()
    {
        setStyle("height: 100%; width: 100%;");
        //
        noLabel.setValue(Msg.GetMsg(Env.GetCtx(), "Available"));
        yesLabel.setValue(Msg.GetMsg(Env.GetCtx(), "Sequence"));
        noLabel.setStyle("text-align:center; display: block;");
        yesLabel.setStyle("text-align:center; display: block;");
        //  For List.
        yesList.setHeight("100%");
        noList.setHeight("100%");
        yesList.setVflex(true);
        noList.setVflex(true);

        var mouseListener = new DoubleClickListener(this);
        yesList.addDoubleClickListener(mouseListener);
        noList.addDoubleClickListener(mouseListener);
        //
        var actionListener = new AcrossListener(this);
        yesList.setSeltype("multiple");
        noList.setSeltype("multiple");

        bAdd.setImage("images/Detail16.png");
        bAdd.addEventListener("onClick", actionListener);

        bRemove.setImage("images/Parent16.png");
        bRemove.addEventListener("onClick", actionListener);

        var crossListMouseListener = new DragListener(this);
        yesList.addOnDropListener(crossListMouseListener);
        noList.addOnDropListener(crossListMouseListener);
        yesList.setItemDraggable(true);
        noList.setItemDraggable(true);

        var withinListener = new WithinYesListener(this);

        bUp.setImage("images/Previous16.png");
        bUp.addEventListener("onClick", withinListener);

        bDown.setImage("images/Next16.png");
        bDown.addEventListener("onClick", withinListener);

        yesList.addOnDropListener(new YesListReOrderListener(this));

        var listHead = new ListHead();
        listHead.setParent(yesList);
        var listHeader = new ListHeader();
        listHeader.appendChild(yesLabel);
        listHead.appendChild(listHeader);

        listHead = new ListHead();
        listHead.setParent(noList);
        listHeader = new ListHeader();
        listHeader.appendChild(noLabel);
        listHead.appendChild(listHeader);

        var span = new Span();
        span.setParent(this);
        span.setStyle("height: 99%; display: inline-block; width: 40%;");
        span.appendChild(noList);
        var vbox = new Vbox();
        vbox.appendChild(bAdd);
        vbox.appendChild(bRemove);
        span = new Span();
        span.setParent(this);
        span.setStyle("height: 99%; display: inline-block; width: 46px");
        span.appendChild(vbox);

        span = new Span();
        span.setParent(this);
        span.setStyle("height: 99%; display: inline-block; width: 40%");
        span.appendChild(yesList);
        vbox = new Vbox();
        vbox.appendChild(bUp);
        vbox.appendChild(bDown);
        span = new Span();
        span.setParent(this);
        span.setStyle("height: 99%; display: inline-block; width: 46px");
        span.appendChild(vbox);
    }  //  Init

    /// <summary>Java <c>loadData()</c>: clears the models, loads the controller data, sets the read/write state and
    /// binds the models to the lists.</summary>
    public void loadData()
    {
        yesModel.removeAllElements();
        noModel.removeAllElements();
        sortTabController?.LoadData();
        //
        setIsChanged(false);
        var readWrite = sortTabController?.IsReadWrite() ?? false;
        bAdd.setEnabled(readWrite);
        bRemove.setEnabled(readWrite);
        bUp.setEnabled(readWrite);
        bDown.setEnabled(readWrite);
        yesList.setEnabled(readWrite);
        noList.setEnabled(readWrite);

        yesList.setItemRenderer(yesModel);
        yesList.setModel(yesModel);
        noList.setItemRenderer(noModel);
        noList.setModel(noModel);
    }  //  loadData

    /// <summary>Java <c>setIsChanged(boolean value)</c>: updates the window toolbar's Save/Ignore enable state.
    /// </summary>
    public void setIsChanged(bool value)
    {
        isChanged = value;
        if (adWindowPanel is not null)
        {
            if (adWindowPanel.getToolbar() is CWindowToolbar toolbar)
            {
                toolbar.enableSave(value);
                toolbar.enableIgnore(value);
            }
        }
    }

    /// <summary>Java <c>migrateValueAcrossLists(Event event)</c>: moves the selected updateable list elements from one
    /// list to the other (and selects them there).</summary>
    public void migrateValueAcrossLists(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        var target = evt?.getTarget() ?? eventArg;
        var source = target;
        if (source is ListItem sourceItem)
        {
            source = sourceItem.getListbox();
        }

        var fromAdd = ReferenceEquals(source, bAdd) || ReferenceEquals(source, noList);
        var listFrom = fromAdd ? noList : yesList;
        var listTo = fromAdd ? yesList : noList;
        var lmFrom = fromAdd ? noModel : yesModel;
        var lmTo = ReferenceEquals(lmFrom, yesModel) ? noModel : yesModel;
        var selectedItems = listFrom.getSelectedItems();
        var selObjects = new List<ListElement?>();
        foreach (var listItem in selectedItems)
        {
            var index = listFrom.getIndexOfItem(listItem);
            var selObject = lmFrom.getElementAt(index) as ListElement;
            selObjects.Add(selObject);
        }

        foreach (var selObject in selObjects)
        {
            if (selObject is null || !selObject.IsUpdateable())
            {
                continue;
            }

            lmFrom.removeElement(selObject);
            lmTo.addElement(selObject);

            //  Enable explicit Save.
            setIsChanged(true);
        }

        foreach (var selObject in selObjects)
        {
            var index = lmTo.indexOf(selObject);
            listTo.setSelectedIndex(index);
        }
    }  //  migrateValueAcrossLists

    /// <summary>Java <c>migrateValueWithinYesList(Event event)</c>: moves the selected sequence entries up or down
    /// (only when both the entry and its neighbour are updateable).</summary>
    public void migrateValueWithinYesList(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        var target = evt?.getTarget() ?? eventArg;
        var selObjects = yesList.getSelectedItems();
        if (selObjects.Count == 0)
        {
            return;
        }

        var length = selObjects.Count;
        var indices = yesList.getSelectedIndices();
        var change = false;
        //
        if (ReferenceEquals(target, bUp))
        {
            for (var i = 0; i < length; i++)
            {
                var index = indices[i];
                if (index == 0)
                {
                    break;
                }

                var selObject = yesModel.getElementAt(index) as ListElement;
                var newObject = yesModel.getElementAt(index - 1) as ListElement;
                if (selObject is null || newObject is null || !selObject.IsUpdateable() || !newObject.IsUpdateable())
                {
                    break;
                }

                yesModel.setElementAt(newObject, index);
                yesModel.setElementAt(selObject, index - 1);
                indices[i] = index - 1;
                change = true;
            }
        }  //  up
        else if (ReferenceEquals(target, bDown))
        {
            for (var i = length - 1; i >= 0; i--)
            {
                var index = indices[i];
                if (index >= yesModel.getSize() - 1)
                {
                    break;
                }

                var selObject = yesModel.getElementAt(index) as ListElement;
                var newObject = yesModel.getElementAt(index + 1) as ListElement;
                if (selObject is null || newObject is null || !selObject.IsUpdateable() || !newObject.IsUpdateable())
                {
                    break;
                }

                yesModel.setElementAt(newObject, index);
                yesModel.setElementAt(selObject, index + 1);
                yesList.setSelectedIndex(index + 1);
                indices[i] = index + 1;
                change = true;
            }
        }  //  down

        //
        if (change)
        {
            yesList.setSelectedIndices(indices);
            setIsChanged(true);
        }
    }  //  migrateValueWithinYesList

    /// <summary>Java <c>registerAPanel(AbstractADWindowPanel panel)</c>.</summary>
    public void registerAPanel(AbstractADWindowPanel panel) => adWindowPanel = panel;

    /// <summary>Java <c>saveData()</c>: only when the window toolbar allows Save; saves the no/yes lists through the
    /// sort-tab controller and reports a save error.</summary>
    public void saveData()
    {
        //  BR [ 1027 ]
        if (adWindowPanel is not null)
        {
            if (adWindowPanel.getToolbar() is not CWindowToolbar toolbar || !toolbar.isSaveEnable())
            {
                return;
            }
        }
        else
        {
            return;
        }

        log.Fine("");
        var noElements = noModel.getElements().OfType<ListElement>().ToList();
        var yesElements = yesModel.getElements().OfType<ListElement>().ToList();
        var info = sortTabController?.SaveData(noElements, yesElements);
        //
        if (info is null)
        {
            setIsChanged(false);
        }
        else
        {
            FDialog.error(windowNo, null, "SaveError", info.ToString());
        }
    }  //  saveData

    /// <summary>Java <c>unregisterPanel()</c>: saves the data and unregisters the window panel.</summary>
    public void unregisterPanel()
    {
        saveData();
        adWindowPanel = null;
    }  //  dispose

    /// <summary>Java <c>activate(boolean b)</c>.</summary>
    public void activate(bool b)
    {
        if (b && !uiCreated)
        {
            createUI();
        }
    }

    /// <summary>Java <c>createUI()</c>: builds the static layout and the sort-tab controller with the addItem hook.
    /// </summary>
    public void createUI()
    {
        if (uiCreated)
        {
            return;
        }

        try
        {
            init();
            if (GridTab is not null)
            {
                sortTabController = new WebSortTabController(this, windowNo, GridTab.GetAD_Table_ID(),
                    GridTab.GetAD_ColumnSortOrder_ID(), GridTab.GetAD_ColumnSortYesNo_ID(),
                    GridTab.GetParent_Column_ID());
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", e);
        }

        uiCreated = true;
    }

    /// <summary>Java <c>dynamicDisplay(int i)</c> - empty in Java.</summary>
    public void dynamicDisplay(int i)
    {
        _ = i;
    }

    /// <summary>Java <c>editRecord(boolean b)</c> - empty in Java.</summary>
    public void editRecord(bool b)
    {
        _ = b;
    }

    /// <summary>Java <c>getDisplayLogic()</c>: the grid tab display logic.</summary>
    public string? getDisplayLogic() => GridTab?.GetDisplayLogic();

    /// <summary>Java <c>getGridTab()</c>: the grid tab.</summary>
    public object? getGridTab() => GridTab;

    /// <summary>Java <c>getTabLevel()</c>: the grid tab level.</summary>
    public int getTabLevel() => GridTab?.GetTabLevel() ?? 0;

    /// <summary>Java <c>getTitle()</c>: the grid tab name.</summary>
    public string? getTitle() => GridTab?.GetName() ?? Title;

    /// <summary>Java <c>isCurrent()</c>.</summary>
    public bool isCurrent() => GridTab is not null && GridTab.IsCurrent();

    /// <summary>Java <c>query()</c>: loadData().</summary>
    public void query() => loadData();

    /// <summary>Java <c>query(boolean currentRows, int currentDays, int i)</c>: loadData().</summary>
    public void query(bool currentRows, int currentDays, int i)
    {
        _ = currentRows;
        _ = currentDays;
        _ = i;
        loadData();
    }

    /// <summary>Java <c>refresh()</c>: loadData().</summary>
    public void refresh() => loadData();

    /// <summary>Java <c>switchRowPresentation()</c> - empty in Java.</summary>
    public void switchRowPresentation()
    {
    }

    /// <summary>Java <c>get_ValueAsString(String variableName)</c>: the window context value.</summary>
    public string? get_ValueAsString(string? variableName) => Env.GetContext(Env.GetCtx(), windowNo, variableName);

    /// <summary>Java <c>afterSave(boolean onSaveEvent)</c> - empty in Java.</summary>
    public void afterSave(bool onSaveEvent)
    {
        _ = onSaveEvent;
    }

    /// <summary>Java <c>onEnterKey()</c> - false in Java.</summary>
    public bool onEnterKey() => false;

    /// <summary>Java <c>getGlobalToolbar()</c>.</summary>
    public CWindowToolbar? getGlobalToolbar() => globalToolbar;

    /// <summary>Java <c>setGlobalToolbar(CWindowToolbar)</c>.</summary>
    public void setGlobalToolbar(CWindowToolbar? toolbar) => globalToolbar = toolbar;

    /// <summary>Java <c>setUnselected(IADTabPanel panel)</c>: no border, full size.</summary>
    public void setUnselected(IADTabPanel panel)
    {
        _ = panel;
        setStyle("border:none;");
        setWidth("100%");
        setHeight("100%");
    }

    /// <summary>Java <c>setSelected(IADTabPanel panel)</c>: sets the toolbar's current panel and the orange border.
    /// </summary>
    public void setSelected(IADTabPanel panel)
    {
        getGlobalToolbar()?.setCurrentPanel(panel);
        setStyle("border-left: 7px solid #fa962f; border-top: 1px solid #fa962f; border-bottom: 1px solid #fa962f; border-right: 1px solid #fa962f;");
        setWidth("99%");
        setHeight("98%");
    }

    /// <summary>Java <c>getGrid()</c> - null.</summary>
    public object? getGrid() => null;

    /// <summary>Java <c>getIncludedPanel()</c> - null.</summary>
    public List<ADTabPanel.EmbeddedPanel> getIncludedPanel() => null!;

    /// <summary>Java <c>getHorizontalIncludedPanel()</c> - null.</summary>
    public List<ADTabPanel.HorizontalEmbeddedPanel> getHorizontalIncludedPanel() => null!;

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public int getWindowNo() => windowNo;

    /// <summary>Java <c>getListPanel()</c> - null.</summary>
    public object? getListPanel() => null;

    /// <summary>Java <c>setIsEmbedded(boolean isEmbedded)</c>.</summary>
    public void setIsEmbedded(bool isEmbedded) => m_isEmbedded = isEmbedded;

    /// <summary>Java <c>isEmbedded()</c>.</summary>
    public bool isEmbedded() => m_isEmbedded;

    /// <summary>Java <c>isGridView()</c> - false in Java.</summary>
    public bool isGridView() => false;

    /// <summary>Java <c>noModel</c> anonymous subclass: inserts the element at its sorted position (binary search).
    /// </summary>
    private sealed class NoListModel : SimpleListModel
    {
        /// <inheritdoc />
        public override void addElement(object? obj)
        {
            var elements = list.ToArray();
            Array.Sort(elements);
            var index = Array.BinarySearch(elements, obj);
            if (index < 0)
            {
                index = -1 * index - 1;
            }

            if (index >= elements.Length)
            {
                list.Add(obj);
            }
            else
            {
                list.Insert(index, obj);
            }

            fireEvent("INTERVAL_ADDED", index, index);
        }
    }

    /// <summary>Java <c>SortTabController</c> anonymous subclass: routes each loaded item to the yes/no model.
    /// </summary>
    private sealed class WebSortTabController : SortTabController
    {
        private readonly WSortTab panel;

        public WebSortTabController(WSortTab panel, int windowNo, int tableId, int columnSortOrderId,
            int columnSortYesNoId, int parentColumnId)
            : base(windowNo, tableId, columnSortOrderId, columnSortYesNoId, parentColumnId)
        {
            this.panel = panel;
        }

        /// <inheritdoc />
        public override void AddItem(ListElement item)
        {
            if (item.IsYes())
            {
                panel.yesModel.addElement(item);
            }
            else
            {
                panel.noModel.addElement(item);
            }
        }
    }

    /// <summary>Java anonymous double-click listener: migrates the value across the lists.</summary>
    private sealed class DoubleClickListener
    {
        private readonly WSortTab panel;

        public DoubleClickListener(WSortTab panel) => this.panel = panel;

        /// <summary>Java <c>onEvent(Event)</c>: on a double click migrate the value across the lists.</summary>
        public void onEvent(object? eventArg)
        {
            var evt = eventArg as ZkEvent;
            if (evt?.getName() == "onDoubleClick")
            {
                panel.migrateValueAcrossLists(eventArg);
            }
        }
    }

    /// <summary>Java anonymous action listener of the add/remove buttons: migrates the value across the lists.</summary>
    private sealed class AcrossListener
    {
        private readonly WSortTab panel;

        public AcrossListener(WSortTab panel) => this.panel = panel;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? eventArg) => panel.migrateValueAcrossLists(eventArg);
    }

    /// <summary>Java anonymous action listener of the up/down buttons: moves the value within the yes list.</summary>
    private sealed class WithinYesListener
    {
        private readonly WSortTab panel;

        public WithinYesListener(WSortTab panel) => this.panel = panel;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? eventArg) => panel.migrateValueWithinYesList(eventArg);
    }

    /// <summary>Java anonymous drop listener of the yes list: reorders within the yes list when an item is dropped on
    /// another item of the same list.</summary>
    private sealed class YesListReOrderListener
    {
        private readonly WSortTab panel;

        public YesListReOrderListener(WSortTab panel) => this.panel = panel;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? eventArg)
        {
            if (eventArg is not DropEvent me)
            {
                return;
            }

            var startItem = me.getDragged() as ListItem;
            var endItem = me.getTarget() as ListItem;
            if (startItem is null || endItem is null)
            {
                return;
            }

            if (ReferenceEquals(startItem.getListbox(), endItem.getListbox())
                && ReferenceEquals(startItem.getListbox(), panel.yesList))
            {
                var startIndex = panel.yesList.getIndexOfItem(startItem);
                var endIndex = panel.yesList.getIndexOfItem(endItem);
                var endElement = panel.yesModel.getElementAt(endIndex);
                var element = panel.yesModel.getElementAt(startIndex);
                panel.yesModel.removeElement(element);
                endIndex = panel.yesModel.indexOf(endElement);
                panel.yesModel.add(endIndex, element);
                panel.yesList.setSelectedIndex(endIndex);
                panel.setIsChanged(true);
            }
        }
    }

    /// <summary>Java nested <c>DragListener</c>: drops an Available item onto the Sequence list, inserting it at the
    /// dropped position.</summary>
    private sealed class DragListener
    {
        private readonly WSortTab panel;

        public DragListener(WSortTab panel) => this.panel = panel;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void onEvent(object? eventArg)
        {
            if (eventArg is not DropEvent me)
            {
                return;
            }

            var endItem = me.getTarget() as ListItem;
            if (endItem is null || !ReferenceEquals(endItem.getListbox(), panel.yesList))
            {
                return;  //  move within noList
            }

            var startItem = me.getDragged() as ListItem;
            if (startItem is null)
            {
                return;
            }

            if (ReferenceEquals(startItem.getListbox(), endItem.getListbox()))
            {
                return;  //  move within the same list
            }

            var startIndex = panel.noList.getIndexOfItem(startItem);
            var element = panel.noModel.getElementAt(startIndex);
            panel.noModel.removeElement(element);
            var endIndex = panel.yesList.getIndexOfItem(endItem);
            panel.yesModel.add(endIndex, element);
            //
            panel.noList.clearSelection();
            panel.yesList.clearSelection();

            panel.yesList.setSelectedIndex(endIndex);
            //
            panel.setIsChanged(true);
        }
    }
}
