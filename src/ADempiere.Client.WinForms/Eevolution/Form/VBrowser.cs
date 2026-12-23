using System.Diagnostics;
using Adempiere.Model;
using Compiere.Apps;
using Compiere.Apps.Forms;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;
using Eevolution.Grid;

namespace Eevolution.Form;

/// <summary>
/// Smart Browser form: the criteria tab (a collapsed <see cref="VBrowserSearch"/> panel), the result grid
/// (<see cref="VBrowserTable"/>), the match/result status line and the toolbar (select all, zoom, export, delete, update) plus
/// the OK/cancel buttons and the optional process-parameter panel. Port of <c>org.eevolution.form.VBrowser</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the ported <see cref="Browser"/> controller and implements <c>ActionListener</c>, <c>ListSelectionListener</c>
/// and <c>ASyncProcess</c>; the port keeps that shape — the class derives from <see cref="Browser"/>, implements
/// <see cref="FormPanel"/> and <see cref="ASyncProcess"/>, and keeps every field, the constructor, the <c>init</c>/
/// <c>statInit</c>/<c>initComponents</c> work, <c>executeQuery</c>, <c>initBrowser</c>, the <c>cmd_*</c> actions, the status
/// helpers, the <c>Worker</c>, <c>getPreferredSize</c>, <c>actionPerformed</c>, <c>valueChanged</c>, the four
/// <c>ASyncProcess</c> members and <c>getPanelParameters</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormFrame</c> → the ported <see cref="FormFrame"/>; <c>CFrame</c> → the ported <see cref="CFrame"/>;
/// <c>FormPanel.init(int, FormFrame)</c>/<c>dispose()</c> → <see cref="Init"/> (the constructor already performs Java's
/// constructor work) / <see cref="Dispose"/>.</item>
/// <item><c>BorderLayout</c> → docking (fill children added before the top/south children); <c>JScrollPane</c> →
/// <see cref="CScrollPane"/>; <c>JTabbedPane</c> → <see cref="CTabbedPane"/>; <c>JPanel</c> → <see cref="CPanel"/>;
/// <c>JToolBar</c> → a <see cref="FlowLayoutPanel"/> hosting the same <see cref="CButton"/>s (a ported <c>CButton</c> is a
/// control, not a <see cref="ToolStripItem"/>, so a WinForms <see cref="ToolStrip"/> cannot host it without a
/// <see cref="ToolStripControlHost"/> wrapper).</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/> taking the source control; the
/// Java <c>e.getActionCommand()</c> guard is not needed because the port wires one handler per button.
/// <c>ListSelectionListener.valueChanged</c> → <see cref="ValueChanged"/> on the ported grid's
/// <see cref="DataGridView.SelectionChanged"/>.</item>
/// <item><c>CollapsiblePanel</c> → the ported <see cref="CollapsiblePanel"/>: Java's <c>add(comp)</c> is
/// <see cref="CollapsiblePanel.Add"/> and <c>setCollapsed</c> is <see cref="CollapsiblePanel.SetCollapsed"/>.</item>
/// <item><c>ProcessPanel</c>/<c>ProcessController.COLUMNS_2</c>/<c>createFieldsAndEditors</c>/<c>hasParameters</c>/
/// <c>refreshContext</c> → the ported <see cref="ProcessPanel"/>/<see cref="ProcessController"/> members with their PascalCase
/// names.</item>
/// <item><c>ConfirmPanel.createOKButton/createRefreshButton/createCancelButton/createZoomButton/createExportButton/
/// createDeleteButton</c> → the ported statics; the two <c>AppsAction</c> buttons (Save/SelectAll) are built the way Java's
/// <c>AppsAction.getButton</c> did and their delegate is wired to <see cref="ActionPerformed"/>.</item>
/// <item><c>AEnv.zoom(container, AD_Window_ID, query)</c> — the ported <see cref="AEnv"/> has no query-aware zoom, so the
/// window is opened through <see cref="AWindow.InitWindow(MQuery)"/> (the same substitute the ported <c>VTreePanel</c> makes).
/// <c>Env.startBrowser(uri)</c> — the ported <see cref="Env"/> has no such member, so the file is opened with the shell
/// (<see cref="ProcessStartInfo.UseShellExecute"/>), which is what the Java call did.</item>
/// <item><c>ADialog.ask(...)</c>/<c>ADialog.error(...)</c> with the message argument: the ported <see cref="ADialog"/> only has
/// the one-argument forms, so the same dialogs are shown with <see cref="MessageBox"/> (the Java message key provides the
/// title and the Java message the text).</item>
/// <item><b>Worker thread (port-only deviation):</b> Java loaded the result rows in a <see cref="Thread"/> (<c>Worker</c>).
/// The ported grid is a WinForms control and must be filled on the UI thread, so the worker body
/// (<see cref="LoadTableData"/>) runs inline; the <c>m_worker</c> field is kept for the Java "worker alive" guards but is
/// never started (the same reason the ported <c>Browser.Exporter</c> documents its threading).</item>
/// <item><c>LinkedHashMap&lt;String, GridField&gt;</c> → <see cref="Dictionary{TKey,TValue}"/>; the parameter map is read from
/// the criteria controller (<see cref="SmallViewController.GetParameters"/> → the field index/editor accessors) because the
/// ported <see cref="VEditor"/> contract has no field accessor.</item>
/// <item><c>main(String[])</c> is the Java test harness (splash + batch login); it is omitted because the port's entry point is
    /// <c>Adempiere.Main</c> (the same omission as the other ported classes).</item>
/// </list>
/// </remarks>
public class VBrowser : Browser, FormPanel, ASyncProcess
{
    /// <summary>The process parameter panel, or <see langword="null"/> (Java <c>processParameterPanel</c>).</summary>
    private ProcessPanel? m_processParameterPanel;

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    protected StatusBar m_statusBar = new();

    /// <summary>Worker, kept for the Java "worker alive" guards (never started, see the class remarks).</summary>
    private Thread? m_worker;

    /// <summary>Waiting dialog, or <see langword="null"/> (Java <c>m_waiting</c>).</summary>
    private Waiting? m_waiting;

    //	Tool Bar
    /// <summary>Cancel button (Java <c>bCancel</c>).</summary>
    private CButton? m_bCancel;

    /// <summary>Delete button (Java <c>bDelete</c>).</summary>
    private CButton? m_bDelete;

    /// <summary>Update button (Java <c>bUpdate</c>).</summary>
    private CButton? m_bUpdate;

    /// <summary>Export button (Java <c>bExport</c>).</summary>
    private CButton? m_bExport;

    /// <summary>OK button (Java <c>bOk</c>).</summary>
    private CButton? m_bOk;

    /// <summary>Search button (Java <c>bSearch</c>).</summary>
    private CButton? m_bSearch;

    /// <summary>Select-all button (Java <c>bSelectAll</c>).</summary>
    private CButton? m_bSelectAll;

    /// <summary>Zoom button (Java <c>bZoom</c>).</summary>
    private CButton? m_bZoom;

    /// <summary>Panel of the search button (Java <c>buttonSearchPanel</c>).</summary>
    private CPanel? m_buttonSearchPanel;

    /// <summary>Centre panel holding the result grid (Java <c>centerPanel</c>).</summary>
    private CScrollPane? m_centerPanel;

    /// <summary>Panel of the foot buttons (Java <c>footButtonPanel</c>).</summary>
    private CPanel? m_footButtonPanel;

    /// <summary>Foot panel (Java <c>footPanel</c>).</summary>
    private CPanel? m_footPanel;

    /// <summary>Graph panel (Java <c>graphPanel</c>).</summary>
    private CPanel? m_graphPanel;

    /// <summary>Process panel (Java <c>processPanel</c>).</summary>
    private CPanel? m_processPanel;

    /// <summary>Search tab (Java <c>searchTab</c>).</summary>
    private CPanel? m_searchTab;

    /// <summary>Tabbed pane (Java <c>tabsPanel</c>).</summary>
    private CTabbedPane? m_tabsPanel;

    /// <summary>Tool bar (Java <c>toolsBar</c>); a flow panel, see the class remarks.</summary>
    private FlowLayoutPanel? m_toolsBar;

    /// <summary>Top panel (Java <c>topPanel</c>).</summary>
    private CPanel? m_topPanel;

    //	Table
    /// <summary>The result grid (Java <c>detail</c>).</summary>
    private VBrowserTable? m_detail;

    /// <summary>The collapsible criteria container (Java <c>collapsibleSearch</c>).</summary>
    private CollapsiblePanel? m_collapsibleSearch;

    /// <summary>The criteria view (Java <c>searchPanel</c>).</summary>
    private VBrowserSearch? m_searchPanel;

    //	Form Frame
    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>
    /// Opens a Smart Browse and returns its frame (Java <c>openBrowse</c>).
    /// </summary>
    /// <param name="windowNo">the parent window number (<c>&gt; 0</c> opens the browser modal).</param>
    /// <param name="browserId">the browse id.</param>
    /// <param name="whereClause">the initial where clause.</param>
    /// <param name="isSOTrx">whether the transactions are sales.</param>
    /// <returns>the frame of the browser.</returns>
    public static CFrame? OpenBrowse(int windowNo, int browserId, string? whereClause, bool isSOTrx)
    {
        var browse = new MBrowse(Env.GetCtx(), browserId, null);
        var modal = false;
        if (windowNo > 0)
        {
            modal = true;
        }

        const string value = "";
        const string keyColumn = "";
        const bool multiSelection = true;
        var ff = new FormFrame(windowNo);
        return new VBrowser(ff, modal, windowNo, value, browse, keyColumn, multiSelection, whereClause, isSOTrx)
            .GetFrame();
    }

    /// <summary>
    /// Detail protected constructor (Java <c>VBrowser(FormFrame, boolean, int, String, MBrowse, String, boolean, String,
    /// Boolean)</c>): the browser is initialised in the frame and the criteria/result view is built.
    /// </summary>
    /// <param name="frame">the parent frame.</param>
    /// <param name="modal">whether the browser is modal.</param>
    /// <param name="WindowNo">the parent window number.</param>
    /// <param name="value">the query value (unused by the Java body).</param>
    /// <param name="browse">the browse model.</param>
    /// <param name="keyColumn">the key column (ignored, as in Java).</param>
    /// <param name="multiSelection">whether multiple rows may be selected.</param>
    /// <param name="whereClause">the initial where clause.</param>
    /// <param name="isSOTrx">whether the transactions are sales.</param>
    public VBrowser(FormFrame frame, bool modal, int WindowNo, string? value,
        MBrowse browse, string? keyColumn, bool multiSelection,
        string? whereClause, bool? isSOTrx)
        : base(modal, WindowNo, value, browse, keyColumn, multiSelection, whereClause)
    {
        ArgumentNullException.ThrowIfNull(frame);

        m_frame = frame;
        m_frame.SetTitle(browse.getTitle());
        var contentPane = m_frame.GetContentPane();
        if (contentPane is not null)
        {
            m_statusBar.Dock = DockStyle.Bottom;
            contentPane.Controls.Add(m_statusBar);
        }

        windowNo = Env.CreateWindowNo(m_frame.GetContainer());
        Env.SetContext(Env.GetCtx(), windowNo, "IsSOTrx", isSOTrx == true ? "Y" : "N");
        SetProcessInfo(frame.GetProcessInfo());
        CopyWinContext();
        SetContextWhere(whereClause);
        //	Init Smart Browse
        Init();
    }

    /// <summary>
    /// Initialises the view (Java <c>init</c>): builds the components and the process panel, sets the status line and runs the
    /// query when the browse asks for it.
    /// </summary>
    public override void Init()
    {
        InitComponents();
        StatInit();
        //
        var no = m_detail?.GetRowCount() ?? 0;
        SetStatusLine(no + " " + Msg.GetMsg(Env.GetCtx(), "SearchRows_EnterQuery"), false);
        SetStatusDB(no.ToString(System.Globalization.CultureInfo.InvariantCulture));
        //
        if (IsExecuteQueryByDefault() && m_searchPanel?.ValidateParameters() is null)
        {
            ExecuteQuery();
        }
    }

    /// <summary>
    /// Static setup: adds the process parameters of the browse to a collapsible panel (Java <c>statInit</c>).
    /// </summary>
    private void StatInit()
    {
        //
        if (GetAD_Process_ID() > 0 && m_processPanel is not null)
        {
            //	FR [ 245 ]
            InitProcessInfo();
            m_processParameterPanel = new ProcessPanel(GetWindowNo(), GetBrowseProcessInfo()!);
            m_processParameterPanel.SetColumns(ProcessController.COLUMNS_2);
            m_processParameterPanel.SetShowButtons(false);
            m_processParameterPanel.SetShowDescription(false);
            _ = m_processParameterPanel.CreateFieldsAndEditors();
            //	If don't have parameters then don't show collapsible panel
            if (m_processParameterPanel.HasParameters())
            {
                //	Add collapsible panel for process pane
                var collapsibleProcess = new CollapsiblePanel(Msg.GetMsg(Env.GetCtx(), "Parameter"));
                _ = collapsibleProcess.Add(m_processParameterPanel.GetPanel());
                collapsibleProcess.PerformLayout();
                m_processPanel.Controls.Add(collapsibleProcess);
            }
        }
    }

    /// <summary>Sets the status line (Java <c>setStatusLine</c>).</summary>
    /// <param name="text">the text.</param>
    /// <param name="error">whether it is an error.</param>
    public void SetStatusLine(string? text, bool error)
    {
        m_statusBar.SetStatusLine(text, error);
        Thread.Yield();
    }

    /// <summary>Sets the database status (Java <c>setStatusDB</c>).</summary>
    /// <param name="text">the text.</param>
    public void SetStatusDB(string? text) => m_statusBar.SetStatusDB(text);

    /// <summary>
    /// Executes the query (Java <c>executeQuery</c>): validates the criteria, prepares the grid, asks about a large result and
    /// loads the rows.
    /// </summary>
    protected void ExecuteQuery()
    {
        //	FR [ 245 ]
        var errorMsg = m_searchPanel?.ValidateParameters();
        if (errorMsg is null)
        {
            if (GetAD_Window_ID() > 1 && m_bZoom is not null)
            {
                m_bZoom.Enabled = true;
            }

            if (m_bSelectAll is not null)
            {
                m_bSelectAll.Enabled = true;
            }

            if (m_bExport is not null)
            {
                m_bExport.Enabled = true;
            }

            if (IsDeleteable() && m_bDelete is not null)
            {
                m_bDelete.Enabled = true;
            }

            //	For Updateable
            if (IsUpdateable() && m_bUpdate is not null)
            {
                m_bUpdate.Enabled = true;
            }

            loadedOK = InitBrowser();

            Env.SetContext(Env.GetCtx(), 0, "currWindowNo", GetWindowNo());
            m_processParameterPanel?.RefreshContext();

            if (m_worker is not null && m_worker.IsAlive)
            {
                return;
            }

            //
            var no = TestCount();
            if (no > 0)
            {
                //	Java: ADialog.ask(getWindowNo(), m_frame.getContainer(), "InfoHighRecordCount", String.valueOf(no)).
                var answer = MessageBox.Show(m_frame?.GetContainer(), no.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Msg.GetMsg(Env.GetCtx(), "InfoHighRecordCount"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            m_frame?.SetCursor(Cursors.WaitCursor);
            SetStatusLine(Msg.GetMsg(Env.GetCtx(), "StartSearch"), false);
            LoadTableData();
        }
        else
        {
            //	Java: ADialog.error(windowNo, m_frame.getContentPane(), "FillMandatory",
            //	Msg.parseTranslation(Env.getCtx(), errorMsg)).
            _ = MessageBox.Show(m_frame?.GetContentPane(), Msg.ParseTranslation(Env.GetCtx(), errorMsg),
                Msg.GetMsg(Env.GetCtx(), "FillMandatory"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Prepares the grid and verifies that the browse has fields (Java <c>initBrowser</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the grid was initialised.</returns>
    private bool InitBrowser()
    {
        //	Init the grid.
        if (m_detail is not null)
        {
            InitBrowserTable(m_detail);
        }

        //
        if (browserFields is null || browserFields.Count == 0)
        {
            //	Java: ADialog.error(getWindowNo(), m_frame.getContainer(), "Error", "No Browse Fields").
            _ = MessageBox.Show(m_frame?.GetContainer(), "No Browse Fields", Msg.GetMsg(Env.GetCtx(), "Error"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            log.Log(LogLevel.Severe, "No Browser for view=" + GetViewName());
            return false;
        }

        return true;
    }

    /// <summary>
    /// Loads the browse rows into the grid (Java's <c>Worker.run</c>); see the class remarks for the threading deviation.
    /// </summary>
    private void LoadTableData()
    {
        //
        var start = Environment.TickCount64;
        var no = 0;
        var dataSql = GetSQL();
        //	Row
        var row = 0;
        //	Delete Row
        if (m_detail is null)
        {
            return;
        }

        m_detail.SetRowCount(row);
        try
        {
            using var statement = GetStatement(dataSql);
            if (statement is not null)
            {
                log.Fine("Start query - " + (Environment.TickCount64 - start) + "ms");
                using var reader = statement.ExecuteReader();
                log.Fine("End query - " + (Environment.TickCount64 - start) + "ms");
                //	Load Table
                row = m_detail.LoadTable(reader);
            }
        }
        catch (Exception e) when (e is System.Data.Common.DbException or InvalidOperationException)
        {
            log.Log(LogLevel.Severe, dataSql ?? "", e);
        }

        //
        log.Fine("#" + no + " - " + (Environment.TickCount64 - start) + "ms");
        m_detail.AutoSize();
        //
        m_frame?.SetCursor(Cursors.Default);
        SetStatusLine(row + " " + Msg.GetMsg(Env.GetCtx(), "SearchRows_EnterQuery"), false);
        SetStatusDB(no.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (no == 0)
        {
            log.Fine(dataSql ?? "");
        }
        else
        {
            if (row > 0 && m_detail.GetRowCount() > 0)
            {
                m_detail.Rows[0].Selected = true;
            }

            m_detail.Focus();
        }

        isAllSelected = IsSelectedByDefault();
        if (isAllSelected)
        {
            SelectedRows(m_detail);
        }

        //	Set Collapsed
        if (row > 0)
        {
            m_collapsibleSearch?.SetCollapsed(IsCollapsibleByDefault());
        }
    }

    /// <summary>Zooms to the selected row's window (Java <c>cmd_zoom</c>).</summary>
    private void CmdZoom()
    {
        if (m_detail is null)
        {
            return;
        }

        m_frame?.SetCursor(Cursors.WaitCursor);

        var query = GetMQuery(m_detail);
        if (query is not null)
        {
            OpenZoomWindow(GetAD_Window_ID(), query);
        }

        m_frame?.SetCursor(Cursors.Default);
        if (m_bZoom is not null)
        {
            m_bZoom.Enabled = false;
        }
    }

    /// <summary>
    /// Opens a window restricted by a query — the substitute for the unported <c>AEnv.zoom(Component, int, MQuery)</c> (the same
    /// substitute the ported <c>VTreePanel</c> makes).
    /// </summary>
    /// <param name="AD_Window_ID">the window id.</param>
    /// <param name="query">the query.</param>
    private static void OpenZoomWindow(int AD_Window_ID, MQuery query)
    {
        var window = new AWindow();
        if (!window.InitWindow(AD_Window_ID, query))
        {
            window.Dispose();
            return;
        }

        AEnv.AddToWindowManager(window);
        AEnv.ShowCenterScreen(window);
    }

    /// <summary>Deletes the selected records (Java <c>cmd_deleteSelection</c>).</summary>
    private void CmdDeleteSelection()
    {
        if (m_detail is null)
        {
            return;
        }

        m_frame?.SetCursor(Cursors.WaitCursor);
        var deleted = false;
        //	Java: ADialog.ask(getWindowNo(), m_frame.getContainer(), "DeleteSelection").
        var answer = MessageBox.Show(m_frame?.GetContainer(), Msg.GetMsg(Env.GetCtx(), "DeleteSelection"),
            Msg.GetMsg(Env.GetCtx(), "DeleteSelection"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer == DialogResult.Yes)
        {
            var records = DeleteSelection(m_detail);
            SetStatusLine(Msg.GetMsg(Env.GetCtx(), "Deleted") + " " + records, false);
            deleted = true;
        }

        m_frame?.SetCursor(Cursors.Default);
        if (m_bDelete is not null)
        {
            m_bDelete.Enabled = false;
        }

        if (deleted)
        {
            ExecuteQuery();
        }
    }

    /// <summary>Updates the selected records (Java <c>cmd_updateSelection</c>).</summary>
    private void CmdUpdateSelection()
    {
        if (m_detail is null)
        {
            return;
        }

        m_frame?.SetCursor(Cursors.WaitCursor);
        //	Java: ADialog.ask(getWindowNo(), m_frame.getContainer(), "UpdateSelection").
        var answer = MessageBox.Show(m_frame?.GetContainer(), Msg.GetMsg(Env.GetCtx(), "UpdateSelection"),
            Msg.GetMsg(Env.GetCtx(), "UpdateSelection"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer == DialogResult.Yes)
        {
            var records = UpdateSelection(m_detail);
            SetStatusLine(Msg.GetMsg(Env.GetCtx(), "Updated") + " " + records, false);
        }

        m_frame?.SetCursor(Cursors.Default);
        if (m_bUpdate is not null)
        {
            m_bUpdate.Enabled = false;
        }
    }

    /// <summary>Builds the tool bar (Java <c>setupToolBar</c>).</summary>
    private void SetupToolBar()
    {
        m_bOk = ConfirmPanel.CreateOKButton(false);
        m_bOk.Click += (_, _) => ActionPerformed(m_bOk);
        m_bSearch = ConfirmPanel.CreateRefreshButton(true);
        m_bSearch.Click += (_, _) => ActionPerformed(m_bSearch);
        m_bCancel = ConfirmPanel.CreateCancelButton(false);
        m_bCancel.Click += (_, _) => ActionPerformed(m_bCancel);
        m_bZoom = ConfirmPanel.CreateZoomButton(true);
        m_bZoom.Click += (_, _) => ActionPerformed(m_bZoom);
        m_bExport = ConfirmPanel.CreateExportButton(true);
        m_bExport.Click += (_, _) => ActionPerformed(m_bExport);
        m_bDelete = ConfirmPanel.CreateDeleteButton(true);
        m_bDelete.Click += (_, _) => ActionPerformed(m_bDelete);
        var updateAction = new AppsAction("Save", null, Msg.GetMsg(Env.GetCtx(), "Update"));
        updateAction.SetDelegate((_, source) => ActionPerformed(source ?? m_bUpdate));
        m_bUpdate = updateAction.GetButton() as CButton;
        var selectAllAction = new AppsAction("SelectAll", null, Msg.GetMsg(Env.GetCtx(), "SelectAll"));
        selectAllAction.SetDelegate((_, source) => ActionPerformed(source ?? m_bSelectAll));
        m_bSelectAll = selectAllAction.GetButton() as CButton;
        m_toolsBar = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Top,
        };
    }

    /// <summary>Initialises the view components (Java <c>initComponents</c>).</summary>
    private void InitComponents()
    {
        var contentPane = m_frame?.GetContentPane();
        if (contentPane is null)
        {
            return;
        }

        m_toolsBar = new FlowLayoutPanel();
        m_tabsPanel = new CTabbedPane();
        m_searchTab = new CPanel();
        m_topPanel = new CPanel();
        //	FR [ 344 ]
        m_searchPanel = new VBrowserSearch(GetWindowNo(), GetAD_Browse_ID(), BrowserSearch.COLUMNS_2);
        _ = m_searchPanel.Init();
        //
        m_buttonSearchPanel = new CPanel();
        m_centerPanel = new CScrollPane();
        m_detail = new VBrowserTable(this);
        m_detail.MultiSelect = true;
        m_detail.SelectionChanged += ValueChanged;
        m_footPanel = new CPanel();
        var footButtonFlow = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight };	//	Java FlowLayout(LEFT)
        m_footButtonPanel = new CPanel();
        m_footButtonPanel.Controls.Add(footButtonFlow);
        m_processPanel = new CPanel();
        m_graphPanel = new CPanel();

        SetupToolBar();

        if (m_bSelectAll is not null)
        {
            m_bSelectAll.Text = Msg.GetMsg(Env.GetCtx(), "SelectAll").Replace("&", "", StringComparison.Ordinal);
            m_bSelectAll.Enabled = false;
            m_toolsBar?.Controls.Add(m_bSelectAll);
        }

        if (m_bZoom is not null)
        {
            m_bZoom.Text = Msg.GetMsg(Env.GetCtx(), "Zoom").Replace("&", "", StringComparison.Ordinal);
            m_bZoom.TabStop = false;
            m_bZoom.Enabled = false;
            if (GetAD_Window_ID() > 0)
            {
                m_toolsBar?.Controls.Add(m_bZoom);
            }
        }

        if (m_bExport is not null)
        {
            m_bExport.Text = Msg.GetMsg(Env.GetCtx(), "Export");
            m_bExport.TabStop = false;
            m_bExport.Enabled = false;
            m_toolsBar?.Controls.Add(m_bExport);
        }

        if (m_bDelete is not null)
        {
            m_bDelete.Text = Msg.GetMsg(Env.GetCtx(), "Delete").Replace("&", "", StringComparison.Ordinal);
            m_bDelete.TabStop = false;
            m_bDelete.Enabled = false;
            //	Add to Toolbar
            if (IsDeleteable())
            {
                m_toolsBar?.Controls.Add(m_bDelete);
            }
        }

        if (m_bUpdate is not null)
        {
            m_bUpdate.Text = Msg.GetMsg(Env.GetCtx(), "Update").Replace("&", "", StringComparison.Ordinal);
            m_bUpdate.TabStop = false;
            m_bUpdate.Enabled = false;
            //	Add to Toolbar
            if (IsUpdateable())
            {
                m_toolsBar?.Controls.Add(m_bUpdate);
            }
        }

        if (m_toolsBar is not null)
        {
            contentPane.Controls.Add(m_toolsBar);
        }

        //	searchTab
        m_searchTab.Dock = DockStyle.Fill;

        //	topPanel
        m_topPanel.Dock = DockStyle.Top;
        m_topPanel.AutoSize = true;
        m_topPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_collapsibleSearch = new CollapsiblePanel(Msg.GetMsg(Env.GetCtx(), "SearchCriteria"));
        if (m_searchPanel is not null)
        {
            _ = m_collapsibleSearch.Add(m_searchPanel.GetPanel());
        }

        m_topPanel.Controls.Add(m_collapsibleSearch);

        if (m_bSearch is not null)
        {
            m_bSearch.Text = Msg.GetMsg(Env.GetCtx(), "StartSearch");
            m_buttonSearchPanel?.Controls.Add(m_bSearch);
        }

        if (m_buttonSearchPanel is not null)
        {
            _ = m_collapsibleSearch.Add(m_buttonSearchPanel);
        }

        //	Java: searchTab.add(topPanel, NORTH) — the fill child is added first so the top child keeps its edge space.
        m_searchTab.Controls.Add(m_centerPanel!);
        m_searchTab.Controls.Add(m_topPanel);

        //	centerPanel.setViewportView(detail)
        if (m_centerPanel is not null && m_detail is not null)
        {
            m_centerPanel.Dock = DockStyle.Fill;
            m_centerPanel.GetViewport().Controls.Add(m_detail);
            m_detail.Dock = DockStyle.Fill;
        }

        //	footPanel
        m_footPanel.Dock = DockStyle.Bottom;
        m_footButtonPanel!.Dock = DockStyle.Bottom;
        m_footButtonPanel.AutoSize = true;
        m_footButtonPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        if (m_bCancel is not null)
        {
            m_footButtonPanel.Controls.Add(m_bCancel);
        }

        if (m_bOk is not null)
        {
            m_footButtonPanel.Controls.Add(m_bOk);
        }

        m_footPanel.Controls.Add(m_footButtonPanel);

        //	processPanel
        m_processPanel!.Dock = DockStyle.Fill;
        m_processPanel.AutoSize = true;
        m_processPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_footPanel.Controls.Add(m_processPanel);

        //	Java: searchTab.add(footPanel, SOUTH).
        m_searchTab.Controls.Add(m_footPanel);

        //	tabsPanel.addTab(Msg.getMsg(ctx, "Search"), searchTab)
        m_tabsPanel!.TabPages.Add(new TabPage(Msg.GetMsg(Env.GetCtx(), "Search")));
        m_tabsPanel.TabPages[0].Controls.Add(m_searchTab);

        //	graphPanel
        m_graphPanel!.Dock = DockStyle.Fill;

        m_tabsPanel.Dock = DockStyle.Fill;
        contentPane.Controls.Add(m_tabsPanel);
    }

    /// <summary>Process action: saves the selection and runs the browse's process (Java <c>cmd_Process</c>).</summary>
    private void CmdProcess()
    {
        if (m_detail is null)
        {
            return;
        }

        m_frame?.SetCursor(Cursors.WaitCursor);
        m_ok = true;
        //	End Worker
        if (m_worker is not null)
        {
            //	worker continues, but it does not block UI
            if (m_worker.IsAlive)
            {
                m_worker.Interrupt();
            }

            log.Config("Worker alive=" + m_worker.IsAlive);
        }

        m_worker = null;
        SaveResultSelection(m_detail);
        SaveSelection(m_detail);
        //	Is Process ok
        var isOk = false;
        //	Valid Process, Selected Keys and process parameters
        if (GetAD_Process_ID() > 0 && GetSelectedKeys() is not null && m_processParameterPanel is not null)
        {
            m_processParameterPanel.GetProcessInfo().SetAD_PInstance_ID(-1);
            // BR [ 249 ]
            if (m_processParameterPanel.ValidateParameters() is null)
            {
                //	Save Parameters
                if (m_processParameterPanel.SaveParameters() is null)
                {
                    //	Get Process Info
                    var pi = m_processParameterPanel.GetProcessInfo();
                    //	Set Selected Values
                    var fieldKey = GetFieldKey();
                    if (fieldKey is not null && fieldKey.GetID() > 0)
                    {
                        var viewColumn = fieldKey.getAD_View_Column();
                        var viewDefinition = MViewDefinition.Get(Env.GetCtx(), viewColumn.AD_View_Definition_ID);
                        if (viewDefinition is not null)
                        {
                            pi.SetAliasForTableSelection(viewDefinition.TableAlias);
                            pi.SetTableSelectionId(viewDefinition.AD_Table_ID);
                        }
                    }

                    pi.SetSelectionValues(GetSelectedValues());
                    //
                    SetBrowseProcessInfo(pi);
                    // Execute Process
                    var worker = new ProcessCtl(this, GetWindowNo(), pi, null);
                    //
                    var msg = Msg.GetMsg(Env.GetCtx(), "Processing");
                    //	For Dialog
                    var getBrowseProcessInfo = GetBrowseProcessInfo();
                    if (m_frame is not null)
                    {
                        m_waiting = m_frame.IsDialog()
                            ? new Waiting(m_frame.GetCDialog(), msg, false,
                                getBrowseProcessInfo?.GetEstSeconds() ?? 0)
                            : new Waiting(m_frame.GetCFrame(), msg, false,
                                getBrowseProcessInfo?.GetEstSeconds() ?? 0);
                    }

                    worker.Run();	//	complete tasks in unlockUI
                    m_waiting?.DoNotWait();
                    SetStatusLine(pi.GetSummary(), pi.IsError());
                    //	For Valid Ok
                    isOk = !pi.IsError();
                }
            }
        }

        m_frame?.SetCursor(Cursors.Default);
        //	For when is ok the process
        if (isOk)
        {
            //	Close
            if (GetParentWindowNo() > 0)
            {
                Dispose();
                return;
            }

            //	Else Reset
            loadedOK = InitBrowser();
            m_collapsibleSearch?.SetCollapsed(false);
        }
    }

    /// <summary>Cancel action (Java <c>cmd_Cancel</c>).</summary>
    private void CmdCancel() => Dispose();

    /// <summary>
    /// Disposes the browser (Java <c>dispose</c>): clears the window context, disposes the criteria view and the frame
    /// (BR [ 394 ]).
    /// </summary>
    public void Dispose()
    {
        //	BR [ 394 ]
        Env.ClearWinContext(GetWindowNo());
        m_searchPanel?.Dispose();
        m_frame?.Dispose();
    }

    /// <summary>Action Search: enables the actions, refreshes the process context and queries (Java <c>cmd_Search</c>).</summary>
    private void CmdSearch()
    {
        if (m_bZoom is not null)
        {
            m_bZoom.Enabled = true;
        }

        if (m_bSelectAll is not null)
        {
            m_bSelectAll.Enabled = true;
        }

        if (m_bExport is not null)
        {
            m_bExport.Enabled = true;
        }

        if (m_bDelete is not null)
        {
            m_bDelete.Enabled = true;
        }

        if (m_bUpdate is not null)
        {
            m_bUpdate.Enabled = true;
        }

        Env.SetContext(Env.GetCtx(), 0, "currWindowNo", GetWindowNo());

        if (GetAD_Process_ID() > 0)
        {
            m_processParameterPanel?.RefreshContext();
        }

        ExecuteQuery();
    }

    /// <summary>Action for export (Java <c>cmd_Export</c>).</summary>
    private void CmdExport()
    {
        if (m_detail is null)
        {
            return;
        }

        m_frame?.SetCursor(Cursors.WaitCursor);
        try
        {
            var file = ExportXLS(m_detail);
            if (file is not null)
            {
                //	Java: Env.startBrowser(file.toURI().toString()); the ported Env has no such member (see the class remarks).
                _ = Process.Start(new ProcessStartInfo(file.FullName) { UseShellExecute = true });
            }
        }
        catch (Exception e)
        {
            throw new Adempiere.Exceptions.AdempiereException("Failed to render report", e);
        }

        m_frame?.SetCursor(Cursors.Default);
        if (m_bExport is not null)
        {
            m_bExport.Enabled = false;
        }
    }

    /// <summary>The form of the browser (Java <c>getForm</c>).</summary>
    /// <returns>the frame, or <see langword="null"/>.</returns>
    public CFrame? GetForm() => m_frame?.GetCFrame();

    /// <summary>The frame of the browser (Java <c>getFrame</c>).</summary>
    /// <returns>the frame, or <see langword="null"/>.</returns>
    public CFrame? GetFrame() => m_frame?.GetCFrame();

    /// <summary>
    /// The preferred size: the frame's preferred size, bounded to <see cref="Browser.WINDOW_WIDTH"/> minus 30 (Java
    /// <c>getPreferredSize</c>).
    /// </summary>
    /// <returns>the size.</returns>
    public Size GetPreferredSize()
    {
        var size = m_frame?.GetPreferredSize() ?? Size.Empty;
        if (size.Width > WINDOW_WIDTH)
        {
            size.Width = WINDOW_WIDTH - 30;
        }

        return size;
    }

    /// <summary>
    /// Action listener of the tool bar and foot buttons (Java <c>actionPerformed</c>). Java compared
    /// <c>e.getSource()</c> with its button fields and ignored an empty action command; the port passes the source directly.
    /// </summary>
    /// <param name="source">the control that raised the action (Java's <c>e.getSource()</c>).</param>
    public void ActionPerformed(Control? source)
    {
        if (source is null)
        {
            return;
        }

        log.Info("VBrowser - actionPerformed: " + source.Name);
        if (ReferenceEquals(source, m_bSelectAll))
        {
            if (m_detail is not null)
            {
                SelectedRows(m_detail);
            }
        }
        else if (ReferenceEquals(source, m_bSearch))
        {
            CmdSearch();
        }
        else if (ReferenceEquals(source, m_bCancel))
        {
            CmdCancel();
        }
        else if (ReferenceEquals(source, m_bOk))
        {
            CmdProcess();
        }
        else if (ReferenceEquals(source, m_bExport))
        {
            CmdExport();
        }
        else if (ReferenceEquals(source, m_bDelete))
        {
            CmdDeleteSelection();
        }
        else if (ReferenceEquals(source, m_bUpdate))
        {
            CmdUpdateSelection();
        }
        else if (ReferenceEquals(source, m_bZoom))
        {
            CmdZoom();
        }
    }

    /// <summary>
    /// Selection listener of the result grid (Java <c>valueChanged(ListSelectionEvent)</c>): keeps the table row and the row
    /// model's current row in step.
    /// </summary>
    /// <param name="sender">the grid.</param>
    /// <param name="e">the event.</param>
    public void ValueChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        if (m_detail is null || m_detail.GetRowCount() == 0)
        {
            return;
        }

        var rowTable = m_detail.GetSelectedRow();
        var rowCurrent = m_detail.GetData().GetCurrentRow();
        log.Config("Row in Table=" + rowTable + ", in Model=" + rowCurrent);
        //  nothing selected
        if (rowTable == -1)
        {
            if (rowCurrent >= 0 && rowCurrent < m_detail.GetRowCount())
            {
                m_detail.Rows[rowCurrent].Selected = true;	//  causes this method to be called again
            }
        }
        else if (rowTable != rowCurrent)
        {
            //	make sure table selection is consistent with model
            m_detail.GetData().SetCurrentRow(rowTable);
        }
    }

    /// <summary>Asynchronous process hook (Java <c>executeASync</c>): nothing to do.</summary>
    /// <param name="pi">the process info.</param>
    public void ExecuteASync(ProcessInfo pi) => _ = pi;

    /// <summary>Whether the UI is locked (Java <c>isUILocked</c>): never.</summary>
    /// <returns><see langword="false"/>.</returns>
    public bool IsUILocked() => false;

    /// <summary>Locks the UI (Java <c>lockUI</c>): nothing to do.</summary>
    /// <param name="pi">the process info.</param>
    public void LockUI(ProcessInfo pi) => _ = pi;

    /// <summary>Unlocks the UI and shows the process result (Java <c>unlockUI</c>).</summary>
    /// <param name="pi">the process info.</param>
    public void UnlockUI(ProcessInfo pi)
    {
        m_processParameterPanel?.SetProcessInfo(pi);
        m_processParameterPanel?.OpenResult();
    }

    /// <summary>
    /// The parameters of the criteria view that are visible and not info-only (Java <c>getPanelParameters</c>).
    /// </summary>
    /// <returns>the fields, keyed by their column-name alias.</returns>
    public override Dictionary<string, GridField>? GetPanelParameters()
    {
        var list = new Dictionary<string, GridField>(StringComparer.Ordinal);
        var searchPanel = m_searchPanel;
        if (searchPanel is null)
        {
            return list;
        }

        for (var i = 0; i < searchPanel.GetFieldSize(); i++)
        {
            var editor = searchPanel.GetEditor(i);
            var field = searchPanel.GetField(i);
            //	BR [ 251 ]
            if (editor is not Control control || !control.Visible || searchPanel.IsInfoOnly(field.GetColumnName()))
            {
                continue;
            }

            list[field.GetColumnNameAlias()] = field;
        }

        //	Default Return
        return list;
    }
    /// <summary>
    /// Initialises the browser panel (Java <c>FormPanel.init(int, FormFrame)</c>): Java's panel had no work to do here, the
    /// controller was already initialised by the constructor.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="frame">the hosting form.</param>
    public void Init(int windowNo, FormFrame frame)
    {
        _ = windowNo;
        _ = frame;
    }

    /// <summary>Frees the panel (Java <c>FormPanel.dispose</c>; explicit interface implementation, see <see cref="FormPanel"/>).</summary>
    void FormPanel.Dispose() => Dispose();
}
