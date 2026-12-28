using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.editor;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.ListPanel</c> (Java 412 lines): the grid view implemented with a listbox. It
/// builds the list columns (width from display type/length, clamped to 100..300px), renders the listbox in the center
/// region with the paging bar in the south region, updates the list model/renderer/paging, keeps the list selection in
/// sync with the grid tab's current row, and reacts to list selection and paging events (navigating the grid tab).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Borderlayout</c>/<c>Center</c>/<c>South</c> → the ported <see cref="Borderlayout"/>,
/// <see cref="Center"/> and <see cref="South"/>; the listbox is the ported <see cref="Listbox"/>; the paging bar is the
/// ported <see cref="Paging"/> stand-in (page size/total size/detailed flag + listener registration).</item>
/// <item><c>GridTable</c> → the ported <see cref="GridTable"/> (<c>getColumnCount/getRowCount/getFields</c>);
/// <c>DisplayType.isNumeric</c> → <see cref="DisplayType.IsNumeric"/>; <c>MSysConfig.getIntValue</c> →
/// <see cref="MSysConfig.GetIntValue(string, int)"/>.</item>
/// <item><c>Events.ON_SELECT</c>/<c>ZulEvents.ON_PAGING</c> → the event names "onSelect"/"onPaging"; the listener is
/// <see cref="onEvent"/> accepting a <see cref="ZkEvent"/> (or the raw target component).</item>
/// <item><c>this.getParent().invalidate()</c> → invalidates a ported parent when present, otherwise the panel itself
/// (the ZK browser re-render is not ported).</item>
/// <item>The Java <c>Map&lt;Integer,String&gt; colnames</c> local in <c>setupColumns</c> is dead code (filled, never
/// read) and is not reproduced; the header columns themselves are built identically.</item>
/// </list>
/// </remarks>
public class ListPanel : Borderlayout
{
    private const int MIN_COLUMN_WIDTH = 100;

    private const int MAX_COLUMN_WIDTH = 300;

    /// <summary>ZK_PAGING_SIZE.</summary>
    public const string PAGE_SIZE_KEY = "ZK_PAGING_SIZE";

    private Listbox? listbox;

    /// <summary>The page size.</summary>
    public int pageSize { get; private set; } = 100;

    private GridField[] gridField = [];

    private GridTable? tableModel;

    private int numColumns = 5;

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    private GridTab? gridTab;

    private bool initFlag;

    private GridTableListModel? listModel;

    private Paging? paging;

    private GridTabListItemRenderer? renderer;

    private South? south;

    /// <summary>Java <c>ListPanel()</c>.</summary>
    public ListPanel() : this(0)
    {
    }

    /// <summary>Java <c>ListPanel(int windowNo)</c>.</summary>
    public ListPanel(int windowNo)
    {
        this.windowNo = windowNo;
        listbox = new Listbox();
        south = new South();
        appendChild(south);

        //  default paging size
        pageSize = MSysConfig.GetIntValue(PAGE_SIZE_KEY, 100);
    }

    /// <summary>Java <c>init(GridTab gridTab)</c>: builds the columns, renders the listbox and syncs the selection.</summary>
    public void init(GridTab gridTab)
    {
        if (initFlag)
        {
            return;
        }

        this.gridTab = gridTab;
        tableModel = gridTab.GetTableModel();

        numColumns = tableModel.GetColumnCount();

        gridField = tableModel.GetFields();

        setupColumns();
        render();

        updateListIndex(true);

        initFlag = true;
    }

    /// <summary>Java <c>isInit()</c>.</summary>
    public bool isInit()
    {
        return initFlag;
    }

    /// <summary>Java <c>activate(GridTab gridTab)</c>: re-inits on a different grid tab, otherwise refreshes the
    /// selection and stops editing.</summary>
    public void activate(GridTab gridTab)
    {
        if (isInit())
        {
            if (!ReferenceEquals(this.gridTab, gridTab))
            {
                initFlag = false;
                init(gridTab);
            }
            else
            {
                renderer?.stopEditing(false);

                var oldSelected = listbox!.getSelectedIndex();
                updateListIndex(false);
                if (listbox.getSelectedIndex() == oldSelected && oldSelected >= 0)
                {
                    listModel!.updateComponent(oldSelected);
                }
            }
        }
        else
        {
            init(gridTab);
        }
    }

    /// <summary>Java <c>refresh(GridTab gridTab)</c>.</summary>
    public void refresh(GridTab gridTab)
    {
        if (!ReferenceEquals(this.gridTab, gridTab))
        {
            initFlag = false;
            init(gridTab);
        }
        else
        {
            renderer?.stopEditing(false);
            listbox!.setModel(listModel);
            updateListIndex(true);
        }
    }

    /// <summary>Java <c>updateListIndex()</c>: moves the list paging to the current row page.</summary>
    public void updateListIndex()
    {
        updateListIndex(false);
    }

    /// <summary>
    /// Java <c>updateListIndex(boolean updateSelectionOnly)</c>: syncs the paging bar/list page and the listbox
    /// selection with the grid tab's current row.
    /// </summary>
    public void updateListIndex(bool updateSelectionOnly)
    {
        if (gridTab is null || listbox is null)
        {
            return;
        }

        var rowIndex = gridTab.IsOpen() ? gridTab.GetCurrentRow() : -1;
        if (pageSize > 0)
        {
            if (paging is not null)
            {
                if (paging.getTotalSize() != gridTab.GetRowCount())
                {
                    paging.setTotalSize(gridTab.GetRowCount());
                }
            }

            var pgIndex = rowIndex % pageSize;
            var pgNo = (rowIndex - pgIndex) / pageSize;

            var pgChange = false;
            if (listModel is not null && listModel.getPage() != pgNo)
            {
                listModel.setPage(pgNo);
                pgChange = true;
            }

            if (paging is not null && paging.getActivePage() != pgNo)
            {
                paging.setActivePage(pgNo);
            }

            if (listbox.getSelectedIndex() != pgIndex)
            {
                if (!updateSelectionOnly)
                {
                    renderer?.stopEditing(false);
                    if (!pgChange)
                    {
                        listModel?.updateComponent(listbox.getSelectedIndex());
                    }

                    listModel?.updateComponent(pgIndex);
                }

                listbox.setSelectedIndex(pgIndex);
            }
        }
        else
        {
            if (listbox.getSelectedIndex() != rowIndex)
            {
                if (!updateSelectionOnly)
                {
                    renderer?.stopEditing(false);
                    listModel?.updateComponent(listbox.getSelectedIndex());
                    listModel?.updateComponent(rowIndex);
                }

                listbox.setSelectedIndex(rowIndex);
            }
        }
    }

    /// <summary>Java <c>setPageSize(int pageSize)</c>.</summary>
    public void setPageSize(int pageSize)
    {
        this.pageSize = pageSize;
    }

    /// <summary>Java <c>clear()</c>: clears the layout children.</summary>
    public void clear()
    {
        getChildren().Clear();
    }

    /// <summary>Java <c>showGrid(boolean bool)</c>.</summary>
    public void showGrid(bool show)
    {
        setVisible(show);
    }

    /// <summary>Java <c>setupColumns()</c>: builds the sortable list head with one ListHeader per displayed grid
    /// field; numeric columns start at 100px, others use display length * 9 (header length * 9 as a minimum), clamped
    /// to 100..300px.</summary>
    private void setupColumns()
    {
        if (initFlag)
        {
            return;
        }

        var header = new ListHead();
        header.setSizable(true);

        var index = 0;
        _ = index;
        for (var i = 0; i < numColumns && i < gridField.Length; i++)
        {
            if (gridField[i].IsDisplayed() && gridField[i].IsDisplayedGrid())
            {
                var colHeader = new ListHeader();
                colHeader.setSort("auto");
                colHeader.setLabel(gridField[i].GetHeader());
                var l = DisplayType.IsNumeric(gridField[i].GetDisplayType())
                    ? 100 : gridField[i].GetDisplayLength() * 9;
                if (gridField[i].GetHeader().Length * 9 > l)
                {
                    l = gridField[i].GetHeader().Length * 9;
                }

                if (l > MAX_COLUMN_WIDTH)
                {
                    l = MAX_COLUMN_WIDTH;
                }
                else if (l < MIN_COLUMN_WIDTH)
                {
                    l = MIN_COLUMN_WIDTH;
                }

                colHeader.setWidth(l.ToString(System.Globalization.CultureInfo.InvariantCulture) + "px");
                header.appendChild(colHeader);
                index++;
            }
        }

        listbox!.appendChild(header);
    }

    /// <summary>Java <c>render()</c>: puts the listbox in the center region, sets up the model/renderer and appends the
    /// detailed paging bar to the south region (or hides the south region when paging is disabled).</summary>
    private void render()
    {
        LayoutUtils.addSclass("adtab-grid-panel", this);

        listbox!.setVflex(true);
        listbox.setFixedLayout(true);
        listbox.addEventListener("onSelect", this);

        LayoutUtils.addSclass("adtab-grid", listbox);

        updateModel();

        var center = new Center();
        center.appendChild(listbox);
        appendChild(center);

        if (pageSize > 0)
        {
            paging = new Paging();
            paging.setPageSize(pageSize);
            paging.setTotalSize(tableModel?.GetRowCount() ?? 0);
            paging.setDetailed(true);
            south!.appendChild(paging);
            paging.addEventListener("onPaging", this);
            renderer!.setPaging(paging);
            if (getParent() is HtmlBasedComponent htmlParent)
            {
                htmlParent.invalidate();
            }
            else if (getParent() is Borderlayout layoutParent)
            {
                layoutParent.invalidate();
            }
            else
            {
                invalidate();
            }
        }
        else
        {
            south!.setVisible(false);
        }
    }

    /// <summary>Java <c>updateModel()</c>: creates the grid-table list model and the list item renderer.</summary>
    private void updateModel()
    {
        listModel = new GridTableListModel(tableModel!, windowNo);
        listModel.setPageSize(pageSize);
        if (renderer != null)
        {
            renderer.stopEditing(false);
        }

        renderer = new GridTabListItemRenderer(gridTab!, windowNo);

        listbox!.setItemRenderer(renderer);
        listbox.setModel(listModel);
    }

    /// <summary>Java <c>deactivate()</c>: stops editing in the renderer.</summary>
    public void deactivate()
    {
        renderer?.stopEditing(false);
    }

    /// <summary>Java <c>onEvent(Event event)</c>: list selection → navigate the grid tab to the row; paging → change
    /// the list page and select row 0.</summary>
    public void onEvent(object? eventArg)
    {
        if (eventArg == null)
        {
            return;
        }

        var target = eventArg is ZkEvent zk ? zk.getTarget() : eventArg;
        if (ReferenceEquals(target, listbox))
        {
            var index = listbox!.getSelectedIndex();
            onSelectedRowChange(index);
        }
        else if (ReferenceEquals(target, paging))
        {
            var pgNo = paging!.getActivePage();
            if (listModel is not null && pgNo != listModel.getPage())
            {
                listbox!.clearSelection();
                listModel.setPage(pgNo);
                listbox.setSelectedIndex(0);
                onSelectedRowChange(0);
            }
        }
    }

    /// <summary>Java private <c>onSelectedRowChange(int index)</c>.</summary>
    private void onSelectedRowChange(int index)
    {
        if (updateModelIndex())
        {
            listModel?.updateComponent(index);
            listbox!.setSelectedIndex(index);
        }
        else if (renderer is not null && !renderer.isInitialize())
        {
            listModel?.updateComponent(index);
            listbox!.setSelectedIndex(index);
        }
    }

    /// <summary>Java private <c>updateModelIndex()</c>: navigates the grid tab to the row selected in the listbox (page
    /// offset included) when the current row differs; true when navigation happened.</summary>
    private bool updateModelIndex()
    {
        var rowIndex = listbox!.getSelectedIndex();
        if (pageSize > 0)
        {
            var start = listModel!.getPage() * listModel.getPageSize();
            rowIndex = start + rowIndex;
        }

        if (gridTab!.GetCurrentRow() != rowIndex)
        {
            renderer?.stopEditing(true);
            gridTab.Navigate(rowIndex);
            return true;
        }

        return false;
    }

    /// <summary>Java <c>getListbox()</c>: the listbox.</summary>
    public Listbox? getListbox()
    {
        return listbox;
    }

    /// <summary>
    /// Java <c>dynamicDisplay(int col)</c>: validates the display properties of the current row's editors (only when
    /// col &lt;= 0 and the grid tab is open); with no rows all editors become read-only, otherwise each editor follows
    /// its field's editability and refreshes its display.
    /// </summary>
    public void dynamicDisplay(int col)
    {
        if (gridTab is null || !gridTab.IsOpen())
        {
            return;
        }

        //  Selective
        if (col > 0)
        {
            return;
        }

        var noData = gridTab.GetRowCount() == 0;
        if (renderer is null)
        {
            return;
        }

        foreach (var comp in renderer.getEditors())
        {
            if (comp is not WEditor editor)
            {
                continue;
            }

            var mField = editor.getGridField();
            if (mField != null && mField.GetIncluded_Tab_ID() <= 0)
            {
                if (noData)
                {
                    editor.setReadWrite(false);
                }
                else
                {
                    var rw = mField.IsEditable(true);  //  r/w - check Context
                    editor.setReadWrite(rw);
                    editor.dynamicDisplay();
                }
            }
        }
    }

    /// <summary>Java <c>setWindowNo(int windowNo)</c>.</summary>
    public void setWindowNo(int windowNo)
    {
        this.windowNo = windowNo;
    }
}
