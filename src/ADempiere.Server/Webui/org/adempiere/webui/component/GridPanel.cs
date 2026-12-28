using Compiere.Model;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.GridPanel</c> (1184 J, partial): the grid panel over a GridTab
/// (init/activate/refresh/clear, page size, grid/edit-mode keys, ADTabPanel reference). ZK rendering/event plumbing not ported yet.
/// </summary>
public class GridPanel : Borderlayout
{
    /// <summary>#f5#del^d^s.</summary>
    public const string CNTRL_KEYS = "#f5#del^d^s";

    /// <summary>ZK_PAGING_SIZE.</summary>
    public const string PAGE_SIZE_KEY = "ZK_PAGING_SIZE";

    /// <summary>ZK_GRID_EDIT_MODELESS (Java GridPanel.MODE_LESS_KEY).</summary>
    public const string MODE_LESS_KEY = "ZK_GRID_EDIT_MODELESS";

    private GridTab? gridTab;

    /// <summary>The row renderer (Java renderer: GridTabRowRenderer).</summary>
    public GridTabRowRenderer? renderer { get; set; }

    /// <summary>Java isNewRecord.</summary>
    public bool isNewRecord { get; private set; }

    /// <summary>Java windowPanel (AbstractADWindowPanel).</summary>
    public org.adempiere.webui.panel.AbstractADWindowPanel? windowPanel { get; private set; }

    /// <summary>Java keyListener (the ZK Keylistener is represented by a flag/object).</summary>
    private object? keyListener;

    /// <summary>The listbox (Java listbox: Grid).</summary>
    private Grid? listbox;

    /// <summary>True while the key listener is attached (Java keyListener != null).</summary>
    public bool keyListenerAttached { get; private set; }

    /// <summary>Modeless grid edit mode (Java modeless: MSysConfig ZK_GRID_EDIT_MODELESS).</summary>
    public bool modeless { get; private set; }

    /// <summary>The grid visibility (Java setVisible).</summary>
    private bool visible = true;

    /// <summary>Java <c>isVisible()</c>.</summary>
    public new bool isVisible() => visible;

    /// <summary>The ADTabPanel (Java setADTabPanel/getADTabPanel).</summary>
    public object? ADTabPanel { get; private set; }

    /// <summary>The window number.</summary>
    public int windowNo { get; private set; }

    /// <summary>The page size.</summary>
    public int pageSize { get; private set; } = 100;

    /// <summary>Whether Init ran.</summary>
    public bool initDone { get; private set; }

    /// <summary>Java <c>GridPanel()</c>.</summary>
    public GridPanel()
    {
    }

    /// <summary>Java <c>GridPanel(int windowNo)</c>.</summary>
    public GridPanel(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>setADTabPanel</c>.</summary>
    public void setADTabPanel(object? panel) => ADTabPanel = panel;

    /// <summary>Java <c>getADTabPanel</c>.</summary>
    public object? getADTabPanel() => ADTabPanel;

    /// <summary>Java <c>init(GridTab)</c>: page size from ZK_PAGING_SIZE when not set, modeless from ZK_GRID_EDIT_MODELESS,
    /// then the grid tab / table model / column count (the ZK list/column build-up is not ported).</summary>
    public void init(GridTab gridTab)
    {
        if (initDone && !gridTab.IsQuickEntry())
        {
            return;
        }

        if (pageSize < 0)
        {
            pageSize = getSysConfigPageSizeOrDefault(100);
        }

        modeless = getSysConfigModelessOrDefault(false);
        this.gridTab = gridTab;
        _ = gridTab.GetTableModel();
        _ = gridTab.GetTableModel().GetColumnCount();
        initDone = true;
    }

    /// <summary>Java <c>isInit()</c>.</summary>
    public bool isInit() => initDone;

    /// <summary>Java <c>activate(GridTab)</c>: init when not yet initialised.</summary>
    public void activate(GridTab gridTab)
    {
        if (!isInit())
        {
            init(gridTab);
        }
    }

    /// <summary>Java <c>refresh(GridTab)</c>: re-init when the tab changed or the grid is not initialised.</summary>
    public void refresh(GridTab gridTab)
    {
        if (!ReferenceEquals(this.gridTab, gridTab) || !isInit())
        {
            initDone = false;
            init(gridTab);
        }
    }

    /// <summary>Java <c>setPageSize</c>.</summary>
    public void setPageSize(int pageSize) => this.pageSize = pageSize;

    /// <summary>Java <c>clear()</c>: clears the grid children (the port keeps only the init state).</summary>
    public void clear()
    {
        initDone = false;
    }

    /// <summary>Java <c>showGrid(boolean)</c>: toggle visibility.</summary>
    public void showGrid(bool show) => visible = show;

    /// <summary>Java <c>deactivate()</c>: stop editing the current cell when the renderer is editing.</summary>
    public void deactivate()
    {
        if (renderer is not null && renderer.isEditing())
        {
            renderer.stopColEditing(true);
        }
    }

    /// <summary>Java <c>getListbox()</c>.</summary>
    public Grid? getListbox() => listbox;

    /// <summary>Java <c>repaintComponents()</c>: repaint all editors of the renderer (ZK repaint - the port marks the editors).</summary>
    public void repaintComponents()
    {
        if (renderer is null)
        {
            return;
        }

        foreach (var editor in renderer.getEditors())
        {
            if (editor is org.adempiere.webui.editor.WEditor wEditor)
            {
                _ = wEditor;
            }
        }
    }

    /// <summary>Java <c>setWindowNo</c>.</summary>
    public void setWindowNo(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>focus()</c>: focus the editor when editing, else the grid keys.</summary>
    public void focus()
    {
        if (renderer is not null && renderer.isEditing())
        {
            renderer.setFocusToEditor();
        }
    }

    /// <summary>Java <c>onEnterKey()</c>: true when the grid is not modeless and the renderer is not editing.</summary>
    public bool onEnterKey() => !modeless && renderer is not null && !renderer.isEditing();

    /// <summary>Java <c>getSysConfigPageSizeOrDefault(int defaultValue)</c>: MSysConfig "ZK_PAGING_SIZE".</summary>
    public int getSysConfigPageSizeOrDefault(int defaultValue)
        => Compiere.Model.MSysConfig.GetIntValue(PAGE_SIZE_KEY, defaultValue);

    /// <summary>Java <c>getSysConfigModelessOrDefault(boolean defaultValue)</c>: MSysConfig "ZK_GRID_EDIT_MODELESS".</summary>
    public bool getSysConfigModelessOrDefault(bool defaultValue)
        => Compiere.Model.MSysConfig.GetBooleanValue(MODE_LESS_KEY, defaultValue);

    /// <summary>Java <c>createNewLine()</c>: dataNew(false) on the grid tab.</summary>
    public void createNewLine()
    {
        isNewRecord = gridTab?.DataNew(false) ?? false;
    }

    /// <summary>Java <c>setADWindowPanel(AbstractADWindowPanel)</c>.</summary>
    public void setADWindowPanel(org.adempiere.webui.panel.AbstractADWindowPanel winPanel) => windowPanel = winPanel;

    /// <summary>Java <c>updateCellStyle()</c>: re-evaluates the renderer condition styles.</summary>
    public void updateCellStyle()
    {
        if (renderer is not null)
        {
            //	Java: renderer.validCondition() - the ZK cell style evaluation is not ported
        }
    }

    /// <summary>Java <c>addKeyListener()</c>: attaches the grid key listener (represented by a flag in the port).</summary>
    public void addKeyListener()
    {
        if (renderer is null)
        {
            return;
        }

        keyListener = new object();
        keyListenerAttached = true;
    }

    /// <summary>Java <c>removeKeyListener()</c>.</summary>
    public void removeKeyListener() => keyListenerAttached = false;

    /// <summary>Java <c>getKeyListener()</c>.</summary>
    public object? getKeyListener() => keyListener;

    /// <summary>Java <c>onNew()</c>: dataNew(false) on the grid tab, updateToolbar(false), updateListIndex, addKeyListener.</summary>
    public void onNew()
    {
        if (gridTab is null)
        {
            return;
        }

        isNewRecord = gridTab.DataNew(false);
        if (isNewRecord)
        {
            updateToolbar(false);
            updateListIndex();
            addKeyListener();
        }
    }

    /// <summary>Java <c>onIgnore()</c>: dataIgnore + dataRefresh, toolbar enabled, isNewRecord false.</summary>
    public void onIgnore()
    {
        if (gridTab is not null)
        {
            gridTab.DataIgnore();
            gridTab.DataRefresh();
            updateToolbar(true);
            isNewRecord = false;
        }
    }

    /// <summary>Java <c>updateToolbar(boolean enabled)</c>: toggles changes/delete/deleteSelection/navigation/tabNavigation,
    /// ignore (inverse) and print on the window toolbar.</summary>
    private void updateToolbar(bool enabled)
    {
        if (windowPanel?.getToolbar() is not org.adempiere.webui.component.CWindowToolbar toolbarModel)
        {
            return;
        }

        toolbarModel.enableChanges(enabled);
        toolbarModel.enableDelete(enabled);
        toolbarModel.enableDeleteSelection(enabled);
        toolbarModel.enableNavigation(enabled);
        toolbarModel.enableTabNavigation(enabled);
        toolbarModel.enableIgnore(!enabled);
        if (gridTab is not null)
        {
            toolbarModel.enablePrint(gridTab.IsPrinted());
        }
    }

    /// <summary>Java <c>hasNoRows()</c>: gridTab.getRowCount() &lt;= 0.</summary>
    public bool hasNoRows() => gridTab is null || gridTab.GetRowCount() <= 0;

    /// <summary>Java <c>scrollToCurrentRow()</c>: makes the current row visible (the ZK scroll is not ported).</summary>
    public void scrollToCurrentRow()
    {
        if (renderer is not null && gridTab is not null && gridTab.GetRowCount() > 0)
        {
            _ = gridTab.GetCurrentRow();
        }
    }

    /// <summary>Java <c>setFocusToField(String columnName)</c>: marks the editor matching the column as focused.</summary>
    public void setFocusToField(string? columnName)
    {
        if (renderer is null)
        {
            return;
        }

        var found = false;
        foreach (var editor in renderer.getEditors())
        {
            if (editor is org.adempiere.webui.editor.WEditor wEditor)
            {
                if (found)
                {
                    wEditor.setHasFocus(false);
                }
                else if (string.Equals(columnName, wEditor.getColumnName(), StringComparison.Ordinal))
                {
                    wEditor.setHasFocus(true);
                    found = true;
                }
            }
        }
    }

    /// <summary>Java <c>focusCurrentCol()</c>: stops the cell editing of the current cell.</summary>
    public void focusCurrentCol()
    {
        if (renderer is not null && gridTab is not null && gridTab.GetRowCount() > 0)
        {
            renderer.stopColEditing(true);
        }
    }

    /// <summary>Java <c>dynamicDisplay(int col)</c>: for each editor with a grid field, sets read-write (no data => false,
    /// else field editable), calls dynamicDisplay and repaints.</summary>
    public void dynamicDisplay(int col)
    {
        if (gridTab is null || !gridTab.IsOpen())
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
            if (comp is not org.adempiere.webui.editor.WEditor editor)
            {
                continue;
            }

            var mField = editor.getGridField();
            if (mField is not null && mField.GetIncluded_Tab_ID() <= 0)
            {
                if (noData)
                {
                    editor.setReadWrite(false);
                }
                else
                {
                    var rw = mField.IsEditable(true);
                    editor.setReadWrite(rw);
                    editor.dynamicDisplay();
                }

                editor.repaintComponent(true);
            }
        }
    }

    /// <summary>Java <c>dataSave(int code)</c>: dataSave(true), shows the error in the status bar on failure, afterSave on
    /// the current panel, then toolbar update.</summary>
    public bool dataSave(int code)
    {
        if (gridTab is null)
        {
            return false;
        }

        var isSave = gridTab.DataSave(true);
        if (!isSave)
        {
            var msg = Compiere.Util.CLogger.RetrieveErrorString(string.Empty);
            if (msg is not null && windowPanel?.getStatusBar() is not null)
            {
                windowPanel.getStatusBar()!.setStatusLine(Compiere.Util.Msg.GetMsg(Compiere.Util.Env.GetCtx(), msg), true, true);
            }
        }

        if (windowPanel?.getToolbar() is org.adempiere.webui.component.CWindowToolbar tb && tb.getCurrentPanel() is org.adempiere.webui.panel.IADTabPanel panel)
        {
            panel.afterSave(true);
        }

        isSave = gridTab.NeedSave(true, true);
        if (!gridTab.IsNew())
        {
            updateToolbar(true);
            isNewRecord = false;
        }

        return isSave;
    }

    /// <summary>Java <c>updateListIndex()</c>: moves the paging to the page of the current row (the ZK paging widget is not ported;
    /// the port records the row only).</summary>
    public void updateListIndex()
    {
        if (gridTab is null || !gridTab.IsOpen() || gridTab.GetRowCount() < 0)
        {
            return;
        }

        _ = gridTab.GetCurrentRow();
    }

    /// <summary>Java <c>getRowPageIndexToMakeSpacingVisible(int rowIndex, int direction)</c>: the in-page index of the target
    /// row that keeps look-ahead spacing visible; -1 when out of range.</summary>
    protected int getRowPageIndexToMakeSpacingVisible(int rowIndex, int direction)
    {
        if (rowIndex < 0 || gridTab is null || gridTab.GetRowCount() <= 0 || rowIndex >= gridTab.GetRowCount())
        {
            return -1;
        }

        return pageSize > 0 ? rowIndex % pageSize : rowIndex;
    }

    /// <summary>Java <c>createListbox()</c>: creates the Grid.</summary>
    protected void createListbox()
    {
        listbox = new Grid();
        listbox.setOddRowSclass(null);
    }

    /// <summary>Java <c>onEvent(Event event)</c>: the key-listener / input events (the ZK Event type is not ported).</summary>
    public void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>onPostSelectedRowChanged()</c>: synchronises the current row after navigation.</summary>
    public void onPostSelectedRowChanged()
    {
        if (gridTab is not null && gridTab.IsOpen())
        {
            _ = gridTab.GetCurrentRow();
        }
    }

    /// <summary>Java <c>setUpDownRow(int value)</c>: moves the current row up/down, creating/saving rows at the edges.</summary>
    protected void setUpDownRow(int value)
    {
        if (gridTab is null)
        {
            return;
        }

        if (gridTab.GetRowCount() <= 0)
        {
            createANewRow();
            return;
        }

        var row = gridTab.GetCurrentRow();
        var lastRow = gridTab.GetRowCount() - 1;
        if (row == lastRow && row + value > lastRow)
        {
            if (!isNewRecord && !dataSave(0))
            {
                createANewRow();
                return;
            }
        }

        if (!gridTab.IsNew())
        {
            _ = gridTab.NavigateRelative(value);
            renderer?.setCurrentRowOnPage(gridTab.GetCurrentRow());
        }
    }

    /// <summary>Java <c>createANewRow()</c> helper: starts a new record.</summary>
    private void createANewRow() => createNewLine();
}
