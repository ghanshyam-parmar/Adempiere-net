using System.Data.Common;
using System.Globalization;
using Adempiere.Eevolution.Grid;
using Adempiere.Exceptions;
using Adempiere.Model;
using Eevolution.Grid;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.desktop;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using org.eevolution.grid;

namespace org.eevolution.form;

/// <summary>
/// Port of <c>org.eevolution.form.WBrowser</c> (Java 910 lines): the ZK Smart Browser window. The class extends the
/// ported <see cref="Eevolution.Grid.Browser"/> controller (Java <c>org.eevolution.grid.Browser</c>) and implements the
/// form controller and async process contracts, exactly like Java (<c>extends Browser implements IFormController,
/// EventListener, ASyncProcess</c>).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ZK component tree is built with the port's component stand-ins (<see cref="Borderlayout"/>,
/// <see cref="North"/>, <see cref="Center"/>, <see cref="Hbox"/>, <see cref="Vbox"/>, <see cref="Separator"/>,
/// <see cref="Panel"/>, <see cref="Tab"/>, <see cref="Tabbox"/>, <see cref="ToolBar"/>, <see cref="Button"/>,
/// <see cref="CustomForm"/>, <see cref="StatusBarPanel"/>). The CSS styling calls (<c>setStyle</c>, <c>setSclass</c>,
/// layout percentages) are widget cosmetics and are omitted; the component state and wiring are kept.</item>
/// <item>The collapsible search container (Java <c>North collapsibleSeach</c>) is a <see cref="North"/> stand-in; the
/// open/closed state is tracked by <see cref="collapsibleSearchOpen"/> (<c>isOpen()</c>/<c>setOpen(boolean)</c>).</item>
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> are the ported <see cref="SqlStatement"/> + <see cref="DbDataReader"/>
/// (<see cref="Browser.GetStatement(string)"/> and <see cref="SqlStatement.ExecuteReader"/>).</item>
/// <item><c>BusyDialog.doHighlighted()</c> is not ported; the dialog is created and disposed (the ZK highlight is a
/// page-level effect).</item>
/// <item><c>ProcessCtl</c> is WinForms-only in the port; the browse process is run through the ported
/// <see cref="ProcessPanel.process()"/> instead of <c>ProcessCtl.run()</c>.</item>
/// <item><c>AMedia</c>/<c>Filedownload.save</c> (browser download) is not ported; the exported file is logged.</item>
/// <item><c>searchGrid</c> is the ported <see cref="WBrowserSearch"/> whose ZK criteria editors are not built yet, so
/// <see cref="getPanelParameters"/> returns an empty map and <c>validateParameters()</c> is valid.</item>
/// </list>
/// </remarks>
public class WBrowser : Browser, IFormController, ASyncProcess
{
    /// <summary>Java <c>m_frame</c>: the hosting custom form (the browser's ZK window).</summary>
    private CustomForm m_frame;

    /// <summary>Java <c>parameterPanel</c>: the process parameter panel of the browse process, when there is one.</summary>
    private ProcessPanel? parameterPanel;

    /// <summary>Java <c>statusBar</c>.</summary>
    protected StatusBarPanel statusBar = new();

    /// <summary>Java <c>bCancel</c>.</summary>
    private Button? bCancel;

    /// <summary>Java <c>bDelete</c>.</summary>
    private Button? bDelete;

    /// <summary>Java <c>bUpdate</c>.</summary>
    private Button? bUpdate;

    /// <summary>Java <c>bExport</c>.</summary>
    private Button? bExport;

    /// <summary>Java <c>bOk</c>.</summary>
    private Button? bOk;

    /// <summary>Java <c>bSearch</c>.</summary>
    private Button? bSearch;

    /// <summary>Java <c>bZoom</c>.</summary>
    private Button? bZoom;

    /// <summary>Java <c>bSelectAll</c>.</summary>
    private Button? bSelectAll;

    /// <summary>Java <c>detail</c>: the smart-browser result table.</summary>
    private WBrowserTable? detail;

    /// <summary>Java <c>searchGrid</c>: the search criteria panel.</summary>
    private WBrowserSearch? searchGrid;

    /// <summary>Java <c>searchTab</c>.</summary>
    private Borderlayout? searchTab;

    /// <summary>Java <c>collapsibleSeach</c> (the North container of the criteria).</summary>
    private North? collapsibleSeach;

    /// <summary>The open state of <see cref="collapsibleSeach"/> (Java <c>isOpen()</c>/<c>setOpen(boolean)</c>).</summary>
    private bool collapsibleSearchOpen = true;

    /// <summary>Java <c>detailPanel</c>.</summary>
    private Borderlayout? detailPanel;

    /// <summary>Java <c>tabsPanel</c>.</summary>
    private Tabbox? tabsPanel;

    /// <summary>Java <c>toolsBar</c>.</summary>
    private ToolBar? toolsBar;

    /// <summary>Java <c>topPanel</c>.</summary>
    private object? topPanel;

    /// <summary>Java <c>m_waiting</c>: the busy dialog while the query runs.</summary>
    private BusyDialog? m_waiting;

    /// <summary>Java <c>getWindowNo()</c>: the window number registered for the browser (inherited from Browser).</summary>
    public int getWindowNo() => GetWindowNo();

    /// <summary>The window number registered for the browser. Compatibility alias used by the ported table.</summary>
    public int WindowNo => GetWindowNo();

    /// <summary>Java <c>openBrowse(int windowNo, int browserId, String whereClause, Boolean isSOTrx)</c>.</summary>
    public static CustomForm? openBrowse(int windowNo, int browserId, string? whereClause, bool? isSOTrx)
    {
        var modal = false;
        if (windowNo > 0)
        {
            modal = true;
        }

        var value = "";
        var keyColumn = "";
        var multiSelection = true;
        var browse = new MBrowse(Env.GetCtx(), browserId, null);
        return new WBrowser(modal, windowNo, value, browse, keyColumn, multiSelection, whereClause, isSOTrx).getForm();
    }

    /// <summary>Java <c>WBrowser(boolean modal, int WindowNo, String value, MBrowse browse, String keyColumn,
    /// boolean multiSelection, String whereClause, Boolean isSOTrx)</c>.</summary>
    public WBrowser(bool modal, int WindowNo, string? value, MBrowse browse,
        string? keyColumn, bool multiSelection, string? whereClause, bool? isSOTrx)
        : base(modal, WindowNo, value, browse, keyColumn, multiSelection, whereClause)
    {
        m_frame = new CustomForm
        {
            Title = browse.getTitle(),
        };

        var desktop = SessionManager.getAppDesktop() as IDesktop;
        var registered = desktop?.registerWindow(this) ?? 0;
        windowNo = registered > 0 ? registered : WindowNo;
        Env.SetContext(Env.GetCtx(), windowNo, "IsSOTrx", isSOTrx == true ? "Y" : "N");
        CopyWinContext();
        SetContextWhere(whereClause);
        //  Init Smart Browse
        init();
    }

    /// <summary>Java <c>onClose()</c>: clears the window context of the browser.</summary>
    public void onClose()
    {
        Env.ClearWinContext(Env.GetCtx(), getWindowNo());
    }

    /// <inheritdoc />
    public override void Init() => init();

    /// <summary>Java <c>init()</c>: builds the components, sets the status line and runs the query when the browse
    /// executes it by default and the parameters are valid.</summary>
    public void init()
    {
        initComponents();
        statInit();
        detail?.setMultiSelection(true);
        var no = detail?.getRowCount() ?? 0;
        setStatusLine(no.ToString(CultureInfo.InvariantCulture) + " "
            + Msg.GetMsg(Env.GetCtx(), "SearchRows_EnterQuery"), false);
        setStatusDB(no.ToString(CultureInfo.InvariantCulture));
        if (IsExecuteQueryByDefault() && searchGrid?.validateParameters() is null)
        {
            executeQuery();
        }
    }

    /// <summary>Java <c>statInit()</c>: initialises the criteria panel and, when the browse has a process, the process
    /// parameter panel.</summary>
    private void statInit()
    {
        searchGrid?.init();
        var search = searchGrid?.getPanel();
        if (search is not null && topPanel is HtmlBasedComponent container)
        {
            container.appendChild(search);
        }

        if (GetAD_Process_ID() > 0)
        {
            InitProcessInfo();
            //  FR [ 245 ] / FR [ 265 ]: the browse process parameters.
            var browseProcessInfo = GetBrowseProcessInfo();
            if (browseProcessInfo is not null)
            {
                parameterPanel = new ProcessPanel(getWindowNo(), browseProcessInfo, "100%", ProcessPanel.COLUMNS_2);
                parameterPanel.SetShowDescription(false);
                parameterPanel.SetShowButtons(false);
                //  Create fields and editors.
                parameterPanel.CreateFieldsAndEditors();
                //  If it has no parameters don't show the collapsible panel.
                if (parameterPanel.HasParameters() && parameterPanel.getPanel() is { } panel)
                {
                    panel.setWidth("100%");
                    panel.setHeight("100%");
                    panel.setStyle("overflow-y:auto");

                    var south = new South();
                    south.setBorder("none");
                    south.setAutoscroll(true);
                    south.setFlex(true);
                    south.setCollapsible(true);
                    south.setTitle(Msg.GetMsg(Env.GetCtx(), "Parameter"));
                    south.appendChild(panel);
                    south.setStyle("background-color: transparent");
                    south.setStyle("border: none");
                    south.setHeight("40%");

                    detailPanel?.appendChild(south);
                }

                detailPanel?.setStyle("overflow-y:auto");
            }
        }
    }

    /// <summary>Java <c>initBrowser()</c>: initialises the result table; reports "No Browse Fields" and returns false
    /// when the browse has no fields.</summary>
    private bool initBrowser()
    {
        if (detail is null)
        {
            return false;
        }

        InitBrowserTable(detail);
        if ((browserFields?.Count ?? 0) == 0)
        {
            FDialog.warn(getWindowNo(), "No Browse Fields", "Error");
            log.Log(Compiere.Util.LogLevel.Severe, "No Browser for view=" + GetViewName());
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    public void setStatusLine(string? text, bool error) => statusBar.setStatusLine(text, error);

    /// <inheritdoc />
    public void setStatusDB(string? text) => statusBar.setStatusDB(text);

    /// <summary>Java <c>executeQuery()</c>: validates the parameters, initialises the table, asks when the count
    /// exceeds the limit, sets the status and runs <see cref="work"/>.</summary>
    protected void executeQuery()
    {
        reloadDependents();
        var errorMsg = searchGrid?.validateParameters();
        if (errorMsg is null)
        {
            if (GetAD_Window_ID() > 1)
            {
                bZoom?.setEnabled(true);
            }

            bSelectAll?.setEnabled(true);
            bExport?.setEnabled(true);
            if (IsDeleteable())
            {
                bDelete?.setEnabled(true);
            }

            if (IsUpdateable())
            {
                bUpdate?.setEnabled(true);
            }

            loadedOK = initBrowser();

            var no = TestCount();
            if (no > 0)
            {
                if (!FDialog.ask(getWindowNo(), m_frame, "InfoHighRecordCount",
                        no.ToString(CultureInfo.InvariantCulture)))
                {
                    return;
                }
            }

            setStatusLine(Msg.GetMsg(Env.GetCtx(), "StartSearch"), false);
            work();
        }
        else
        {
            FDialog.warn(getWindowNo(),
                Msg.ParseTranslation(Env.GetCtx(), errorMsg), "FillMandatory");
        }
    }

    /// <summary>Java <c>reloadDependents()</c>: stores the current window number for dependent calls and refreshes the
    /// process parameter panel context.</summary>
    private void reloadDependents()
    {
        Env.SetContext(Env.GetCtx(), 0, "currWindowNo", getWindowNo().ToString(CultureInfo.InvariantCulture));
        //  Java parameterPanel.refreshContext().
        parameterPanel?.RefreshContext();
    }

    /// <summary>Java <c>cmd_zoom()</c>: zooms to the window referenced by the browse with the selected-rows query.</summary>
    private void cmd_zoom()
    {
        showBusyDialog();
        if (detail is not null)
        {
            var query = GetMQuery(detail);
            if (query is not null)
            {
                AEnv.zoom(GetAD_Window_ID(), query);
            }
        }

        hideBusyDialog();
    }

    /// <summary>Java <c>cmd_deleteSelection()</c>: confirms, deletes the selected rows, reports the count and re-runs
    /// the query.</summary>
    private void cmd_deleteSelection()
    {
        if (FDialog.ask(getWindowNo(), m_frame, "DeleteSelection"))
        {
            var records = detail is null ? 0 : DeleteSelection(detail);
            setStatusLine(Msg.GetMsg(Env.GetCtx(), "Deleted") + " " + records, false);
            executeQuery();
        }
    }

    /// <summary>Java <c>cmd_updateSelection()</c>: confirms, updates the selected rows and reports the count.</summary>
    private void cmd_updateSelection()
    {
        if (FDialog.ask(getWindowNo(), m_frame, "UpdateSelection"))
        {
            var records = detail is null ? 0 : UpdateSelection(detail);
            setStatusLine(Msg.GetMsg(Env.GetCtx(), "Updated") + " " + records, false);
        }
    }

    /// <summary>Java <c>getSelectedRowKeys()</c>: the record ids of the selected rows (multi-selection checkboxes when
    /// present, otherwise the current row).</summary>
    public List<int> getSelectedRowKeys()
    {
        var selectedDataList = new List<int>();
        if (detail is null || keyColumnIndex == -1)
        {
            return selectedDataList;
        }

        var model = detail.getModel();
        if (isMultiSelection)
        {
            var rows = detail.getRowCount();
            for (var row = 0; row < rows; row++)
            {
                var data = model?.getValueAt(row, keyColumnIndex);
                if (data is IDColumn dataColumn && dataColumn.IsSelected())
                {
                    if (dataColumn.GetRecord_ID() is int id)
                    {
                        selectedDataList.Add(id);
                    }
                }
            }
        }

        if (selectedDataList.Count == 0)
        {
            var row = detail.getSelectedRow();
            if (row != -1)
            {
                var data = model?.getValueAt(row, keyColumnIndex);
                if (data is IDColumn idColumn)
                {
                    if (idColumn.GetRecord_ID() is int id)
                    {
                        selectedDataList.Add(id);
                    }
                }

                if (data is int value)
                {
                    selectedDataList.Add(value);
                }
            }
        }

        return selectedDataList;
    }

    /// <summary>Java <c>setupToolBar()</c>: creates the toolbar actions and their buttons.</summary>
    private void setupToolBar()
    {
        try
        {
            toolsBar = new ToolBar();
            bSearch = new WAppsAction(ConfirmPanel.A_REFRESH, null, ConfirmPanel.A_REFRESH).getButton();
            bOk = new WAppsAction(ConfirmPanel.A_OK, null, ConfirmPanel.A_OK).getButton();
            bCancel = new WAppsAction(ConfirmPanel.A_CANCEL, null, ConfirmPanel.A_CANCEL).getButton();
            bZoom = new WAppsAction(ConfirmPanel.A_ZOOM, null, ConfirmPanel.A_ZOOM).getButton();
            bExport = new WAppsAction(ConfirmPanel.A_EXPORT, null, ConfirmPanel.A_EXPORT).getButton();
            bDelete = new WAppsAction(ConfirmPanel.A_DELETE, null, ConfirmPanel.A_DELETE).getButton();
            bUpdate = new WAppsAction("Save", null, ConfirmPanel.A_CUSTOMIZE).getButton();
            bSelectAll = new WAppsAction("SelectAll", null, Msg.GetMsg(Env.GetCtx(), "SelectAll")).getButton();
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Warning, e.Message, e);
        }
    }

    /// <summary>Java <c>initComponents()</c>: builds the toolbar, the search criteria tab with its collapsible search
    /// container and result detail, the confirm buttons and the status bar.</summary>
    private void initComponents()
    {
        toolsBar = new ToolBar();
        bZoom = new Button();
        bExport = new Button();
        bDelete = new Button();
        bUpdate = new Button();
        tabsPanel = new Tabbox();
        searchTab = new Borderlayout();
        collapsibleSeach = new North();
        topPanel = new Hbox();
        searchGrid = new WBrowserSearch(getWindowNo(), GetAD_Browse_ID(), WBrowserSearch.COLUMNS_2);
        detail = new WBrowserTable(this);
        detail.addEventListener("onSelect", this);
        bCancel = new Button();
        bOk = new Button();
        detailPanel = new Borderlayout();

        var mainLayout = new Borderlayout();

        setupToolBar();

        if (bSelectAll is not null)
        {
            bSelectAll.setLabel(Msg.GetMsg(Env.GetCtx(), "SelectAll").Replace("&", ""));
            bSelectAll.setEnabled(false);
            bSelectAll.addActionListener(new Action(selectedRows));
            toolsBar.appendChild(bSelectAll);
        }

        if (bZoom is not null)
        {
            bZoom.setLabel(Msg.GetMsg(Env.GetCtx(), "Zoom").Replace("&", ""));
            bZoom.setEnabled(false);
            bZoom.addActionListener(new Action(cmd_Zoom));
            //  Only enable if exist a reference
            if (GetAD_Window_ID() > 0)
            {
                toolsBar.appendChild(bZoom);
            }
        }

        if (bExport is not null)
        {
            bExport.setLabel(Msg.GetMsg(Env.GetCtx(), "Export"));
            bExport.setEnabled(false);
            bExport.addActionListener(new Action(cmd_Export));
            toolsBar.appendChild(bExport);
        }

        if (bDelete is not null)
        {
            bDelete.setLabel(Msg.GetMsg(Env.GetCtx(), "Delete").Replace("&", ""));
            bDelete.setEnabled(false);
            bDelete.addActionListener(new Action(cmd_deleteSelection));
            if (IsDeleteable())
            {
                toolsBar.appendChild(bDelete);
            }
        }

        if (bUpdate is not null)
        {
            bUpdate.setLabel(Msg.GetMsg(Env.GetCtx(), "Update").Replace("&", ""));
            bUpdate.setEnabled(false);
            bUpdate.addActionListener(new Action(cmd_updateSelection));
            if (IsUpdateable())
            {
                toolsBar.appendChild(bUpdate);
            }
        }

        m_frame.setWidth("100%");
        m_frame.setHeight("100%");
        m_frame.appendChild(mainLayout);
        mainLayout.setWidth("100%");
        mainLayout.setHeight("100%");

        var north = new North();
        north.appendChild(toolsBar);
        mainLayout.appendChild(north);

        searchTab = new Borderlayout();

        topPanel = new Hbox();

        if (bSearch is not null)
        {
            bSearch.setLabel(Msg.GetMsg(Env.GetCtx(), "StartSearch"));
            bSearch.addActionListener(new Action(cmd_Search));
        }

        var vbox = new Vbox();
        vbox.appendChild(topPanel);
        vbox.appendChild(bSearch);
        vbox.setWidth("100%");

        var div = new Panel();
        div.appendChild(vbox);
        div.setWidth("100%");
        div.setHeight("100%");

        collapsibleSeach.appendChild(div);
        searchTab.appendChild(collapsibleSeach);

        detail.setWidth("100%");
        detail.setHeight("100%");
        var dCenter = new Center();
        dCenter.appendChild(detail);
        dCenter.setBorder("none");
        detail.vflex = true;
        detail.fixedLayout = true;
        dCenter.setFlex(true);
        dCenter.setAutoscroll(true);

        detailPanel.setHeight("100%");
        detailPanel.setWidth("100%");
        detailPanel.appendCenter(detail);

        div.appendChild(detailPanel);
        searchTab.appendCenter(detailPanel);

        var hbox = new Hbox();

        bCancel.addActionListener(new Action(cmd_Cancel));
        bOk.addActionListener(new Action(cmd_Ok));

        var confirmDiv = new Panel();
        hbox.appendChild(bCancel);
        hbox.appendChild(bOk);
        confirmDiv.appendChild(hbox);
        var separator = new Separator();
        confirmDiv.appendChild(separator);
        confirmDiv.appendChild(statusBar);

        searchTab.appendSouth(confirmDiv);

        var tabSearch = new Tab();
        tabSearch.addEventListener("onSelect", this);
        tabSearch.Label = Msg.GetMsg(Env.GetCtx(), "Search").Replace("&", "");

        tabsPanel.appendChild(tabSearch);
        tabsPanel.appendChild(searchTab);

        mainLayout.appendCenter(tabsPanel);
    }

    /// <summary>Java <c>cmd_Zoom()</c>: the zoom button action.</summary>
    private void cmd_Zoom() => cmd_zoom();

    /// <summary>Java <c>cmd_Ok()</c>: saves the result selection and, when the browse has a process with selected keys
    /// and valid parameters, runs the process with the alias/table/selection values; closes the browser when it was
    /// opened from a parent window, otherwise re-initialises it.</summary>
    private void cmd_Ok()
    {
        log.Config("OK=" + true);
        m_ok = true;

        if (detail is not null)
        {
            SaveResultSelection(detail);
            SaveSelection(detail);
        }

        //  Is Process ok
        var isOk = false;
        //  Valid Process, Selected Keys and process parameters
        if (GetAD_Process_ID() > 0 && GetSelectedKeys() is not null && parameterPanel is not null)
        {
            if (parameterPanel.processInfo is ProcessInfo pi)
            {
                pi.SetAD_PInstance_ID(-1);
                //  FR [ 265 ]
                if (parameterPanel.validateParameters() is null)
                {
                    //  Save Parameters
                    if (parameterPanel.saveParameters() is null)
                    {
                        if (GetFieldKey() is { } fieldKey && fieldKey.GetID() > 0)
                        {
                            var viewColumn = fieldKey.getAD_View_Column();
                            var viewDefinition = viewColumn is null
                                ? null
                                : MViewDefinition.Get(Env.GetCtx(), viewColumn.AD_View_Definition_ID);
                            if (viewDefinition is not null)
                            {
                                pi.SetAliasForTableSelection(viewDefinition.TableAlias);
                                pi.SetTableSelectionId(viewDefinition.AD_Table_ID);
                            }
                        }

                        //  Set Selected Values
                        pi.SetSelectionValues(GetSelectedValues());
                        SetBrowseProcessInfo(pi);
                        //  Execute Process: ProcessCtl is WinForms-only in the port; the panel runs the process
                        showBusyDialog();
                        parameterPanel.process();
                        hideBusyDialog();
                        setStatusLine(pi.GetSummary(), pi.IsError());
                        //  For Valid Ok
                        isOk = !pi.IsError();
                    }
                }
            }
        }

        //  For when is ok the process
        if (isOk)
        {
            //  Close
            if (GetParentWindowNo() > 0)
            {
                Env.ClearWinContext(Env.GetCtx(), getWindowNo());
                (SessionManager.getAppDesktop() as IDesktop)?.closeActiveWindow();
                return;
            }

            //  Else Reset
            loadedOK = initBrowser();
            collapsibleSearchOpen = true;
        }
    }

    /// <summary>Java <c>showBusyDialog()</c>.</summary>
    private void showBusyDialog()
    {
        m_waiting = new BusyDialog();
    }

    /// <summary>Java <c>hideBusyDialog()</c>.</summary>
    private void hideBusyDialog()
    {
        m_waiting?.dispose();
        m_waiting = null;
    }

    /// <summary>Java <c>cmd_Cancel()</c>: clears the window context and closes the active browser window.</summary>
    private void cmd_Cancel()
    {
        Env.ClearWinContext(Env.GetCtx(), getWindowNo());
        (SessionManager.getAppDesktop() as IDesktop)?.closeActiveWindow();
    }

    /// <summary>Java <c>cmd_Search()</c>: enables the result actions and executes the query.</summary>
    private void cmd_Search()
    {
        bZoom?.setEnabled(true);
        bSelectAll?.setEnabled(true);
        bExport?.setEnabled(true);
        bDelete?.setEnabled(true);
        bUpdate?.setEnabled(true);
        executeQuery();
    }

    /// <summary>Java <c>cmd_Export()</c>: exports the detail table to XLS (the ZK download save is substituted by a
    /// log line; the file is produced by <see cref="Browser.ExportXLS"/>).</summary>
    private void cmd_Export()
    {
        bExport?.setEnabled(false);
        try
        {
            var file = detail is null ? null : ExportXLS(detail);
            if (file is not null)
            {
                log.Info("Export file=" + file.FullName);
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException("Failed to render report", e);
        }

        bExport?.setEnabled(true);
    }

    /// <summary>Java <c>work()</c>: runs the main query, loads the detail table, updates the status line and DB count,
    /// toggles the collapsible search container (open when there are no rows), and applies the default row selection.</summary>
    public void work()
    {
        SqlStatement? m_pstmt = null;
        DbDataReader? m_rs = null;
        var dataSql = GetSQL();
        var start = Environment.TickCount64;

        //  Clear Table
        detail?.setRowCount(0);
        try
        {
            m_pstmt = GetStatement(dataSql);
            log.Fine("Start query - " + (Environment.TickCount64 - start) + "ms");
            m_rs = m_pstmt?.ExecuteReader();
            log.Fine("End query - " + (Environment.TickCount64 - start) + "ms");
            if (m_rs is not null)
            {
                detail?.loadTable(m_rs);
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, dataSql, e);
        }
        finally
        {
            m_rs?.Dispose();
            m_pstmt?.Dispose();
        }

        //
        var no = detail?.getRowCount() ?? 0;
        log.Fine("#" + no + " - " + (Environment.TickCount64 - start) + "ms");
        detail?.autoSize();
        //

        setStatusLine(no.ToString(CultureInfo.InvariantCulture) + " "
            + Msg.GetMsg(Env.GetCtx(), "SearchRows_EnterQuery"), false);
        setStatusDB(no.ToString(CultureInfo.InvariantCulture));
        if (no == 0)
        {
            //  FR [ 252 ]
            if (!collapsibleSearchOpen)
            {
                collapsibleSearchOpen = true;
            }

            log.Fine(dataSql);
        }
        else
        {
            if (collapsibleSearchOpen)
            {
                collapsibleSearchOpen = false;
            }

            detail?.setFocus(true);
        }

        isAllSelected = IsSelectedByDefault();
        if (isAllSelected)
        {
            selectedRows();
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: on a select event of the detail table the clicked row becomes the
    /// current row of the browser data (edit mode).</summary>
    public void onEvent(object? evt)
    {
        if (evt is null)
        {
            return;
        }

        //  For Click: click on selected row to enter edit mode
        var index = detail?.getSelectedRow() ?? -1;
        if (index >= 0)
        {
            detail?.getData()?.SetCurrentRow(index);
        }
    }

    /// <summary>Java <c>getForm()</c>: the custom form hosting the browser.</summary>
    public CustomForm getForm() => m_frame;

    /// <inheritdoc />
    ADForm? IFormController.GetForm() => m_frame;

    /// <summary>Java <c>lockUI(ProcessInfo pi)</c> - empty in Java.</summary>
    public void lockUI(ProcessInfo? pi)
    {
    }

    /// <summary>Java <c>unlockUI(ProcessInfo pi)</c>: passes the process info to the parameter panel and opens the
    /// result.</summary>
    public void unlockUI(ProcessInfo? pi)
    {
        if (parameterPanel is not null)
        {
            if (pi is not null)
            {
                parameterPanel.SetProcessInfo(pi);
            }

            //  Java: parameterPanel.openResult() (the no-argument controller method).
            parameterPanel.OpenResult();
        }
    }

    /// <summary>Java <c>isUILocked()</c> - false in Java.</summary>
    public bool isUILocked() => false;

    /// <summary>Java <c>executeASync(ProcessInfo pi)</c> - empty in Java.</summary>
    public void executeASync(ProcessInfo? pi)
    {
    }

    /// <inheritdoc />
    void ASyncProcess.LockUI(ProcessInfo pi) => lockUI(pi);

    /// <inheritdoc />
    void ASyncProcess.UnlockUI(ProcessInfo pi) => unlockUI(pi);

    /// <inheritdoc />
    bool ASyncProcess.IsUILocked() => isUILocked();

    /// <inheritdoc />
    void ASyncProcess.ExecuteASync(ProcessInfo pi) => executeASync(pi);

    /// <summary>Java <c>getPanelParameters()</c>: the visible, non-info-only search field editors as GridFields keyed by
    /// parameter name. The ported search grid does not build its criteria editors yet, so the map is empty.</summary>
    public Dictionary<string, GridField> getPanelParameters()
    {
        _ = searchGrid;
        return [];
    }

    /// <inheritdoc />
    public override Dictionary<string, GridField>? GetPanelParameters() => getPanelParameters();

    /// <summary>Java <c>selectedRows()</c>: selects/deselects all rows in the key column and flips <c>isAllSelected</c>.</summary>
    private void selectedRows()
    {
        if (detail is null)
        {
            return;
        }

        var topIndex = detail.isShowTotals() ? 2 : 1;
        var rows = detail.getRowCount();
        var model = detail.getModel();
        var selectedList = new int[rows];
        if (isAllSelected)
        {
            for (var row = 0; row <= rows - topIndex; row++)
            {
                var data = model?.getValueAt(row, keyColumnIndex);
                if (data is IDColumn dataColumn)
                {
                    dataColumn.SetSelected(true);
                    model?.setValueAt(dataColumn, row, keyColumnIndex);
                }

                selectedList[row] = row;
            }

            detail.setSelectedIndices(selectedList);
        }
        else
        {
            for (var row = 0; row <= rows - topIndex; row++)
            {
                var data = model?.getValueAt(row, keyColumnIndex);
                if (data is IDColumn dataColumn)
                {
                    dataColumn.SetSelected(false);
                    model?.setValueAt(dataColumn, row, keyColumnIndex);
                }
            }

            detail.clearSelection();
        }

        isAllSelected = !isAllSelected;
    }
}
