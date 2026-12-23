using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Swing.Layout;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// From-scratch window built <b>only</b> from the ported Swing classes (Java names, Java namespaces): a <see cref="CFrame"/> (Java
/// <c>CFrame</c>, the window frame superclass of <c>AWindow</c>), a <see cref="CPanel"/> laid out with <see cref="BorderLayout"/>
/// (Java <c>JPanel</c> + <c>BorderLayout</c>), a <see cref="MenuStrip"/> carrying ported <see cref="CMenuItem"/>s (the port's
/// <c>JMenuBar</c>/<c>JMenu</c> mapping), a toolbar row of <see cref="CButton"/>s (Java <c>JToolBar</c> + <c>CButton</c>), a
/// <see cref="CTabbedPane"/> (Java <c>CTabbedPane</c>), one <see cref="CTable"/> per tab (Java <c>CTable</c>), a
/// <see cref="CCheckBox"/> and a <see cref="CToggleButton"/> (Java <c>CCheckBox</c>/<c>CToggleButton</c>), <see cref="CLabel"/>s and a
/// <see cref="StatusBar"/> (Java <c>StatusBar</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>Scope:</b> a scratch reimplementation of the record window for parity work: it reads the same dictionary objects as Java
/// (<c>AD_Window</c> ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ <c>AD_Tab</c> ÃƒÂ¢Ã¢â‚¬Â Ã¢â‚¬â„¢ <c>AD_Field</c>ÃƒÂ¢Ã¢â‚¬Â¹Ã‹â€ <c>AD_Column</c>), shows the Java menu bar (<c>APanel.createMenu</c> action
/// commands) and the Java toolbar order, loads each tab's rows with the Java lookup/list/IsActive rules, keeps the parent/child tab link
/// (the selected record of the parent tab filters the child tab) and dispatches the Java action commands.
/// </para>
/// <para>
/// <b>Documented deviation:</b> the class name <c>AWindowScratch</c> marks this as a scratch implementation; Java's own record window
/// class is <c>AWindow</c>, which already exists in the port (<see cref="AWindow"/>, built on <see cref="APanel"/>). No Java class is
/// duplicated and the scratch window reuses Java-named Swing parts unchanged.
/// </para>
/// </remarks>
public sealed class AWindowScratch : CFrame
{
    private const int RowLimit = 100;

    /// <summary>The Java menu bar titles (<c>APanel.createMenu</c> order).</summary>
    private static readonly string[] MenuTitles = ["File", "Edit", "View", "Go", "Tools", "Window", "Help"];

    /// <summary>The Java <c>APanel.createMenu</c> actions per menu (Java action command names; <see langword="null"/> = separator).</summary>
    private static readonly string?[][] MenuActions =
    [
        ["PrintScreen", "ScreenShot", "Report", "Print", "PrintPreview", "Export", null, "End", "Logout", "Exit"],
        ["New", "Save", null, "Copy", "Delete", "DeleteSelection", "Ignore", "Refresh", null, "Find", "Lock"],
        ["InfoProduct", "InfoBPartner", "InfoAccount", "InfoSchedule", "InfoMRP", "InfoCRP", null, "InfoOrder",
            "InfoInvoice", "InfoInOut", "InfoPayment", "InfoCashLine", "InfoAssignment", "InfoAsset", null, "Attachment",
            "Chat", "History", null, "Multi"],
        ["First", "Previous", "Next", "Last", null, "Parent", "Detail", null, "ZoomAcross", "Request", "Process", "Archive",
            "Home"],
        ["Calculator", "Calendar", "Editor", "Script", "WinSize", "WorkFlow", null, "Preference"],
        [],
        ["Help", "Online", "EMailSupport", "About"],
    ];

    /// <summary>The Java toolbar actions in <c>APanel.createMenu</c> order (separators omitted).</summary>
    private static readonly string[] ToolbarActions =
    [
        "Ignore", "Help", "New", "Copy", "Delete", "DeleteSelection", "Save", "Refresh", "Find", "Attachment", "Chat", "Multi",
        "History", "Home", "Parent", "Detail", "First", "Previous", "Next", "Last", "Report", "Archive", "PrintPreview", "Print",
        "ZoomAcross", "WorkFlow", "Request", "Process", "InfoProduct", "End",
    ];

    /// <summary>The Java <c>Multi</c> action's toggle label (Java <c>APanel</c> "Grid toggle").</summary>
    private const string MultiLabel = "Multi";

    private static readonly Dictionary<string, string> s_primaryKeys = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> s_actionTexts = new(StringComparer.Ordinal);

    private readonly int m_AD_Window_ID;
    private readonly int m_windowNo;
    private string m_windowName = string.Empty;
    private string m_windowDescription = string.Empty;
    private string m_windowHelp = string.Empty;
    private readonly List<JavaTab> m_tabs = [];
    private readonly List<string?> m_rowKeys = [];
    private readonly Dictionary<int, string?> m_tabSelectedKeys = new();
    private readonly List<(string Action, CButton Button)> m_toolbarButtons = [];

    private CPanel m_contentPane = null!;
    private CPanel m_toolbarPanel = null!;
    private CTabbedPane m_tabbedPane = null!;
    private CTable m_table = null!;
    private readonly List<CTable> m_tables = [];
    private StatusBar m_statusBar = null!;
    private CCheckBox m_activeOnly = null!;
    private CToggleButton m_multiToggle = null!;
    private CLabel m_tabLabel = null!;
    private int m_currentTab = -1;
    private readonly List<(CTable Table, int Row, int Column, object? Value)> m_dirty = [];
    private readonly HashSet<(CTable Table, int Row)> m_newRows = [];
    private bool m_loading;
    private AZoomAcross? m_lastZoom;
    private MQuery? m_lastFindQuery;

    /// <summary>The window id (<c>AD_Window_ID</c>).</summary>
    public int AD_Window_ID => m_AD_Window_ID;

    /// <summary>The Java window name (<c>AD_Window.Name</c>).</summary>
    public string WindowName => m_windowName;

    /// <summary>The selected tab index.</summary>
    public int CurrentTabIndex => m_currentTab;

    /// <summary>The tab titles (<c>AD_Tab.Name</c> in <c>SeqNo</c> order).</summary>
    public IReadOnlyList<string> TabTitles => m_tabs.Select(tab => tab.Name).ToList();

    /// <summary>The column headers of the current tab.</summary>
    public IReadOnlyList<string> ColumnTitles => m_table.Columns.Cast<DataGridViewColumn>().Select(column => column.HeaderText).ToList();

    /// <summary>The number of list-reference combo columns on the current tab (diagnostics).</summary>
    public int ComboColumnCount => m_table.Columns.Cast<DataGridViewColumn>().Count(column => column is DataGridViewComboBoxColumn);

    /// <summary>The number of right-aligned numeric columns on the current tab (diagnostics).</summary>
    public int RightAlignedColumnCount => m_table.Columns.Cast<DataGridViewColumn>().Count(column =>
        column.DefaultCellStyle.Alignment == DataGridViewContentAlignment.MiddleRight);

    /// <summary>The number of date-picker columns on the current tab (diagnostics).</summary>
    public int DateColumnCount => m_table.Columns.Cast<DataGridViewColumn>().Count(column => column is DatePickerColumn);

    /// <summary>The row count of the current tab.</summary>
    public int RowCount => m_table.Rows.Count;

    /// <summary>The status line text (Java <c>StatusBar.setStatusLine</c>).</summary>
    public string StatusText => m_statusBar.GetStatusLine();

    /// <summary>The number of top-level menus.</summary>
    public int MenuCount => MainMenuStrip?.Items.Count ?? 0;

    /// <summary>The number of action entries (separators excluded) across the drop-down menus (diagnostics).</summary>
    public int MenuActionCount => MainMenuStrip?.Items.Cast<ToolStripMenuItem>().Sum(menu => menu.DropDownItems.OfType<ToolStripMenuItem>().Count()) ?? 0;

    /// <summary>The number of zoom targets the last ZoomAcross action found (diagnostics; -1 when it was not run).</summary>
    public int ZoomTargetCount => m_lastZoom?.TargetCount ?? -1;

    /// <summary>The number of toolbar buttons.</summary>
    public int ToolbarCount => m_toolbarButtons.Count;

    /// <summary>The Java action command executed last.</summary>
    public string? LastAction { get; private set; }

    private sealed record JavaField(string Label, string ColumnName, int ReferenceId, int ReferenceValueId, int FieldLength,
        string LookupTable, string LookupKey, string LookupDisplay, bool IsList, bool IsReadOnly, bool IsMandatory, int AD_Field_ID);

    private sealed class JavaTab
    {
        public int TabId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string TableName { get; set; } = string.Empty;
        public string WhereClause { get; set; } = string.Empty;
        public int Level { get; set; }
        public string LinkColumn { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Help { get; set; } = string.Empty;
        public List<JavaField> Fields { get; } = [];
    }

    /// <summary>Creates and loads the window for one dictionary window (Java <c>AWindow.initWindow(AD_Window_ID, MQuery)</c>).</summary>
    /// <param name="adWindowId">the <c>AD_Window_ID</c>.</param>
    public AWindowScratch(int adWindowId)
    {
        m_AD_Window_ID = adWindowId;
        m_windowNo = Env.CreateWindowNo(this);
        LoadDefinition();
        InitFrame();
        LoadTab(0);
        FormClosed += (_, _) => Env.ClearWinContext(Env.GetCtx(), m_windowNo);
    }

    /// <summary>The Java action label: <c>Msg.getMsg(ctx, actionCode)</c> with the Swing mnemonic <c>&amp;</c> removed.</summary>
    /// <param name="action">the Java action code.</param>
    /// <returns>the display text.</returns>
    private static string ActionText(string action)
    {
        if (s_actionTexts.TryGetValue(action, out var cached))
        {
            return cached;
        }

        var text = action;
        try
        {
            var message = Msg.GetMsg(Env.GetCtx(), action);
            if (!string.IsNullOrEmpty(message) && !message.StartsWith("??", StringComparison.Ordinal))
            {
                text = message.Replace("&", string.Empty, StringComparison.Ordinal).Trim();
            }
        }
        catch (Exception)
        {
            //	No message table available: the action code is shown.
        }

        s_actionTexts[action] = text;
        return text;
    }

    /// <summary>The role-filtered entries that are not shown in the menu bar for the current user/role (diagnostics).</summary>
    /// <returns>the hidden Java action codes.</returns>
    public static IReadOnlyList<string> HiddenActions()
        => MenuActions.SelectMany(menu => menu).Where(action => action is not null && !IsActionVisible(action)).Select(action => action!).ToList();
    /// <summary>Builds the frame: Java <c>APanel.initPanel</c>'s composition (menu bar, toolbar, tabs, status bar).</summary>
    private void InitFrame()
    {
        Text = "ADempiere";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1000, 620);
        MinimumSize = new Size(640, 400);
        BackColor = Compiere.Plaf.CompierePalette.Secondary3;

        //	Java: m_window.setJMenuBar(menuBar) and the panel in the content pane (BorderLayout).
        MainMenuStrip = BuildMenuBar();

        m_contentPane = new CPanel { Dock = DockStyle.Fill, Name = "APanelLayout" };
        var borderLayout = new BorderLayout();
        m_contentPane.SetLayout(borderLayout);
        Controls.Add(m_contentPane);

        //	Java: toolBar (JToolBar) NORTH of the panel, above the tabbed pane.
        var toolbarPanel = new CPanel { Dock = DockStyle.Top };
        var flowLayout = new FlowLayout(FlowLayout.LEFT, 0, 0);
        toolbarPanel.SetLayout(flowLayout);
        foreach (var action in ToolbarActions)
        {
            var text = ActionText(action);
            if (string.Equals(action, MultiLabel, StringComparison.Ordinal))
            {
                //	Java aMulti is a toggle (CToggleButton): the grid shows one row per record or a flat list.
                m_multiToggle = new CToggleButton(text);
                m_multiToggle.Click += (_, _) =>
                {
                    PerformAction(action);
                    m_multiToggle.Checked = !m_multiToggle.Checked;
                };
                m_toolbarPanel = toolbarPanel;
                flowLayout.Add(toolbarPanel, m_multiToggle);
                m_toolbarButtons.Add((action, new CButton(text)));
                continue;
            }

            var button = new CButton(text);
            button.Click += (_, _) => PerformAction(action);
            flowLayout.Add(toolbarPanel, button);
            m_toolbarButtons.Add((action, button));
        }

        borderLayout.Add(m_contentPane, toolbarPanel, BorderLayout.NORTH);

        //	Java: statusBar SOUTH of the panel.
        m_statusBar = new StatusBar();
        m_statusBar.Dock = DockStyle.Bottom;
        borderLayout.Add(m_contentPane, m_statusBar, BorderLayout.SOUTH);

        //	Java: tabbedPane CENTER; each tab hosts one grid (CTable).
        m_tabbedPane = new CTabbedPane();
        m_tabbedPane.Dock = DockStyle.Fill;
        m_tabbedPane.SelectedIndexChanged += (_, _) =>
        {
            if (m_tabbedPane.SelectedIndex >= 0 && m_tabbedPane.SelectedIndex != m_currentTab)
            {
                LoadTab(m_tabbedPane.SelectedIndex);
            }
        };
        borderLayout.Add(m_contentPane, m_tabbedPane, BorderLayout.CENTER);

        //	Java: one tab per AD_Tab, each hosting its own grid (CTable); the caption is the tab name.
        foreach (var tab in m_tabs)
        {
            var table = CreateTable();
            table.Dock = DockStyle.Fill;
            var page = new TabPage(tab.Name);
            page.Controls.Add(table);
            m_tabbedPane.TabPages.Add(page);
            m_tables.Add(table);
        }

        if (m_tables.Count > 0)
        {
            m_table = m_tables[0];
        }

        //	Java: the panel's info/status widgets ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â a filter check box (CCheckBox) and a tab label (CLabel).
        //	Java labels the check box with the element text of the IsActive column (Msg.getElement).
        m_activeOnly = new CCheckBox("Active", selected: true);
        m_activeOnly.CheckedChanged += (_, _) => LoadTab(m_currentTab);
        m_tabLabel = new CLabel(string.Empty);
        m_contentPane.Controls.SetChildIndex(m_tabbedPane, 0);
    }

    private CTable CreateTable()
    {
        var table = new CTable
        {
            Dock = DockStyle.Fill,
            ReadOnly = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
            BackgroundColor = Compiere.Plaf.CompierePalette.White,
            BorderStyle = BorderStyle.None,
        };
        table.CellValueChanged += (_, e) =>
        {
            if (!m_loading && e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                m_dirty.Add((table, e.RowIndex, e.ColumnIndex, table.Rows[e.RowIndex].Cells[e.ColumnIndex].Value));
            }
        };
        //	Java VCombo never lets a bad list value break the editor: a DataError is swallowed here like the JComboBox editor.
        table.DataError += (_, e) => e.ThrowException = false;
        table.SelectionChanged += (_, _) =>
        {
            if (table.IsHandleCreated)
            {
                UpdateTitle();
            }
        };
        return table;
    }
    private MenuStrip BuildMenuBar()
    {
        var menuBar = new MenuStrip { Dock = DockStyle.Top };
        for (var menuIndex = 0; menuIndex < MenuTitles.Length; menuIndex++)
        {
            var menu = new CMenuItem(ActionText(MenuTitles[menuIndex]));
            if (menuIndex == 5)
            {
                //	Java WindowMenu.buildChildMenus: ShowAllWindow, CloseOtherWindows, CloseAllWindows, separator, the open windows.
                foreach (var windowAction in new[] { "ShowAllWindow", "CloseOtherWindows", "CloseAllWindows" })
                {
                    var item = new CMenuItem(ActionText(windowAction));
                    item.Click += (_, _) => PerformAction(windowAction);
                    _ = menu.DropDownItems.Add(item);
                }

                _ = menu.DropDownItems.Add(new ToolStripSeparator());
                _ = menu.DropDownItems.Add(new CMenuItem(Text) { Checked = true, Enabled = false });
            }
            else
            {
                //	Java APanel.createMenu: role-conditional entries are only added when the role allows them (isAllow_Info_*, isShowAcct,
                //	isCanExport, isPersonalLock, isShowPreference, MUser.isAdministrator, #SysAdmin, isWorkflowProcess). Separators are only
                //	kept between two added entries.
                var pendingSeparator = false;
                foreach (var action in MenuActions[menuIndex])
                {
                    if (action is null)
                    {
                        pendingSeparator = menu.DropDownItems.Count > 0;
                        continue;
                    }

                    if (!IsActionVisible(action))
                    {
                        continue;
                    }

                    if (pendingSeparator)
                    {
                        _ = menu.DropDownItems.Add(new ToolStripSeparator());
                        pendingSeparator = false;
                    }

                    var item = new CMenuItem(ActionText(action));
                    item.Click += (_, _) => PerformAction(action);
                    _ = menu.DropDownItems.Add(item);
                }
            }

            _ = menuBar.Items.Add(menu);
        }

        return menuBar;
    }

    /// <summary>
    /// Builds the window help document text (Java <c>GridWindow.getHelpDoc(boolean)</c>; the same structure as <see cref="Help"/>'s
    /// document: window description/help, a Tabs index, and per tab the heading, description, help, a Fields index and one section per
    /// displayed field). The scratch window has no <c>GridWindow</c>, so the document is built from its own dictionary tabs.
    /// </summary>
    /// <returns>the HTML text.</returns>
    public string BuildHelpHtml()
    {
        var ctx = Env.GetCtx();
        var nl = Environment.NewLine;
        var doc = new System.Text.StringBuilder();
        void Append(string? text) => doc.Append(text).Append(nl);

        var title = Msg.GetMsg(ctx, "Window") + ": " + m_windowName;
        doc.Append("<html><head><title>").Append(title).Append("</title></head><body>").Append(nl);
        if (m_windowDescription.Length > 0)
        {
            Append("<p><i>" + m_windowDescription + "</i></p>");
        }

        if (m_windowHelp.Length > 0)
        {
            Append("<p>" + m_windowHelp + "</p>");
        }

        doc.Append("<a name=\"Tabs\"></a><h3 align=\"left\">Tabs</h3>").Append(nl);
        doc.Append("<p>");
        for (var index = 0; index < m_tabs.Count; index++)
        {
            if (index > 0)
            {
                doc.Append(" | ");
            }

            doc.Append("<a href=\"#Tab").Append(index).Append("\">").Append(m_tabs[index].Name).Append("</a>");
        }

        doc.Append("</p>").Append(nl);
        doc.Append("<p>&nbsp;</p>").Append(nl);

        for (var index = 0; index < m_tabs.Count; index++)
        {
            var tab = m_tabs[index];
            doc.Append("<table border=\"1px\" cellspacing=\"0\" width=\"100%\">").Append(nl);
            doc.Append("<tr><th><a name=\"Tab").Append(index).Append("\"></a><h2>")
                .Append(Msg.GetMsg(ctx, "Tab")).Append(": ").Append(tab.Name).Append("</h2></th>")
                .Append("<th>&nbsp;&nbsp;<a href=\"#Tabs\" title=\"Up one level\">..</a></th></tr>").Append(nl);
            doc.Append("<tr><th><i>").Append(tab.Description.Length == 0 ? "&nbsp;" : tab.Description)
                .Append("</i></th></tr>").Append(nl);
            doc.Append("<tr><td colspan=\"2\">").Append(nl);
            if (tab.Help.Length > 0)
            {
                doc.Append("<p>").Append(tab.Help).Append("</p>").Append(nl);
            }

            doc.Append("<a name=\"Fields").Append(index).Append("\"></a><h4 align=\"left\">Fields</h4>").Append(nl);
            doc.Append("<p>");
            for (var fieldIndex = 0; fieldIndex < tab.Fields.Count; fieldIndex++)
            {
                if (fieldIndex > 0)
                {
                    doc.Append(" | ");
                }

                doc.Append("<a href=\"#Field").Append(index).Append('_').Append(fieldIndex).Append("\">")
                    .Append(tab.Fields[fieldIndex].Label).Append("</a>");
            }

            doc.Append("</p>").Append(nl);
            for (var fieldIndex = 0; fieldIndex < tab.Fields.Count; fieldIndex++)
            {
                doc.Append("<a name=\"Field").Append(index).Append('_').Append(fieldIndex).Append("\"></a><h3>")
                    .Append(tab.Fields[fieldIndex].Label).Append("</h3>").Append(nl);
            }

            doc.Append("</td></tr></table>").Append(nl);
        }

        doc.Append("</body></html>");
        return doc.ToString();
    }

    /// <summary>
    /// Applies a Find query to the current tab and reloads it (Java <c>GridTab.setQuery(MQuery)</c> / <c>setQuery(null)</c> to clear).
    /// </summary>
    /// <param name="query">the query, or <see langword="null"/> to clear the restriction.</param>
    public void ApplyFindQuery(MQuery? query)
    {
        m_lastFindQuery = query;
        LoadTab(m_currentTab);
        if (query is not null && query.IsActive())
        {
            SetStatus("Find query: " + query.GetInfo());
        }
    }


    /// <summary>
    /// Builds the <c>GridField[]</c> of the current tab for the ported Find dialog (Java <c>GridTab.getFields()</c>): one
    /// <see cref="GridField"/> per displayed field, created from its <see cref="MField"/> through <see cref="GridFieldVO.Create"/>.
    /// </summary>
    /// <param name="tabIndex">the tab index.</param>
    /// <returns>the fields the Find dialog searches.</returns>
    private GridField[] BuildFindFields(int tabIndex)
    {
        var tab = m_tabs[tabIndex];
        var fields = new List<GridField>();
        foreach (var field in tab.Fields)
        {
            if (field.AD_Field_ID <= 0)
            {
                continue;
            }

            try
            {
                var mfield = new MField(Env.GetCtx(), field.AD_Field_ID);
                var vo = GridFieldVO.Create(Env.GetCtx(), m_windowNo, tabIndex, m_AD_Window_ID, tab.TabId, false, mfield);
                fields.Add(new GridField(vo));
            }
            catch (Exception)
            {
                //	A field that cannot be prepared for the Find dialog is skipped (Java's Find only uses what GridTab built).
            }
        }

        return [.. fields];
    }

    /// <summary>The number of Find fields built for the current tab (diagnostics).</summary>
    public int FindFieldCount => BuildFindFields(m_currentTab).Length;

    /// <summary>
    /// Java <c>CmdFind</c>: opens the ported Find dialog for the current tab with its fields and the extended where clause.
    /// </summary>
    private void OpenFind()
    {
        var tab = m_tabs[m_currentTab];
        var findFields = BuildFindFields(m_currentTab);
        var tableId = DB.GetSQLValue(null, "SELECT AD_Table_ID FROM AD_Tab WHERE AD_Tab_ID=?", tab.TabId);
        var find = new Compiere.Apps.Search.Find(this, m_windowNo, tab.Name, tab.TabId, tableId, tab.TableName, tab.WhereClause,
            findFields, 10);
        var query = find.GetQuery();
        find.Dispose();
        m_lastFindQuery = query;
        SetStatus(query is null ? ActionText("Find") : "Find: " + query);
    }

    /// <summary>Java <c>CmdZoomAcross</c>: opens the zoom-target popup (AZoomAcross) for the selected record.</summary>
    private void OpenZoomAcross()
    {
        var rowIndex = m_table.CurrentRow?.Index ?? -1;
        if (rowIndex < 0 || rowIndex >= m_rowKeys.Count || m_rowKeys[rowIndex] is null)
        {
            return;
        }

        var tab = m_tabs[m_currentTab];
        var keyColumn = PrimaryKeyColumn(tab.TableName);
        var query = new MQuery();
        if (keyColumn.EndsWith("_ID", StringComparison.Ordinal) && int.TryParse(m_rowKeys[rowIndex], out var recordId))
        {
            query.AddRestriction(keyColumn, MQuery.EQUAL, recordId);
        }
        else
        {
            query.AddRestriction(keyColumn, MQuery.EQUAL, m_rowKeys[rowIndex]);
        }

        m_lastZoom = new AZoomAcross(m_table, tab.TableName, m_AD_Window_ID, query);
        SetStatus("ZoomAcross");
    }


    /// <summary>
    /// The Java <c>APanel.createMenu</c> role checks: whether an entry is added for the current user/role (<c>MRole.getDefault()</c>,
    /// <c>MUser.get(ctx)</c>, <c>#SysAdmin</c>, <c>AEnv.isWorkflowProcess()</c>). All other actions are unconditional.
    /// </summary>
    /// <param name="action">the Java action code.</param>
    /// <returns>whether the entry is shown.</returns>
    private static bool IsActionVisible(string action)
    {
        var ctx = Env.GetCtx();
        switch (action)
        {
            case "Export":
                return string.Equals(MRole.GetDefault().IsCanExport, "Y", StringComparison.OrdinalIgnoreCase);
            case "Lock":
                return string.Equals(MRole.GetDefault().IsPersonalLock, "Y", StringComparison.OrdinalIgnoreCase);
            case "InfoProduct":
                return MRole.GetDefault().IsAllow_Info_Product();
            case "InfoBPartner":
                return MRole.GetDefault().IsAllow_Info_BPartner();
            case "InfoAccount":
                return string.Equals(MRole.GetDefault().IsShowAcct, "Y", StringComparison.OrdinalIgnoreCase)
                       && MRole.GetDefault().IsAllow_Info_Account();
            case "InfoSchedule":
                return MRole.GetDefault().IsAllow_Info_Schedule();
            case "InfoMRP":
                return MRole.GetDefault().IsAllow_Info_MRP();
            case "InfoCRP":
                return MRole.GetDefault().IsAllow_Info_CRP();
            case "InfoOrder":
                return MRole.GetDefault().IsAllow_Info_Order();
            case "InfoInvoice":
                return MRole.GetDefault().IsAllow_Info_Invoice();
            case "InfoInOut":
                return MRole.GetDefault().IsAllow_Info_InOut();
            case "InfoPayment":
                return MRole.GetDefault().IsAllow_Info_Payment();
            case "InfoCashLine":
                return MRole.GetDefault().IsAllow_Info_CashJournal();
            case "InfoAssignment":
                return MRole.GetDefault().IsAllow_Info_Resource();
            case "InfoAsset":
                return MRole.GetDefault().IsAllow_Info_Asset();
            case "Script":
                return MUser.Get(ctx).IsAdministrator();
            case "WinSize":
                return string.Equals(Env.GetContext(ctx, "#SysAdmin"), "Y", StringComparison.Ordinal);
            case "WorkFlow":
                return AEnv.IsWorkflowProcess();
            case "Preference":
                return MRole.GetDefault().IsShowPreference();
            default:
                return true;
        }
    }


    private void LoadDefinition()
    {
        using (var statement = DB.PrepareStatement(
                   "SELECT Name, COALESCE(Description,''), COALESCE(Help,'') FROM AD_Window WHERE AD_Window_ID=? AND IsActive='Y'",
                   parameters: [m_AD_Window_ID]))
        using (var reader = statement.ExecuteReader())
        {
            if (reader.Read() && !reader.IsDBNull(0))
            {
                m_windowName = reader.GetString(0);
                m_windowDescription = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                m_windowHelp = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
            }
        }

        if (m_windowName.Length == 0)
        {
            throw new InvalidOperationException("Window not found: " + m_AD_Window_ID);
        }

        var tabRows = new List<(int TabId, string Name, string TableName, string WhereClause, int Level, string LinkColumn, string Description, string Help)>();
        using (var statement = DB.PrepareStatement(
                   "SELECT tab.AD_Tab_ID, tab.Name, t.TableName, COALESCE(tab.WhereClause,''), tab.TabLevel, COALESCE(c.ColumnName,''), COALESCE(tab.Description,''), COALESCE(tab.Help,'') "
                   + "FROM AD_Tab tab JOIN AD_Table t ON t.AD_Table_ID = tab.AD_Table_ID "
                   + "LEFT JOIN AD_Column c ON c.AD_Column_ID = tab.AD_Column_ID "
                   + "WHERE tab.AD_Window_ID=? AND tab.IsActive='Y' ORDER BY tab.SeqNo", parameters: [m_AD_Window_ID]))
        using (var reader = statement.ExecuteReader())
        {
            while (reader.Read())
            {
                tabRows.Add((
                    reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                    reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                    reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                    reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                    reader.IsDBNull(7) ? string.Empty : reader.GetString(7)));
            }
        }

        foreach (var (tabId, name, tableName, whereClause, level, linkColumn, description, help) in tabRows)
        {
            if (tabId <= 0 || tableName.Length == 0)
            {
                continue;
            }

            var tab = new JavaTab
            {
                TabId = tabId,
                Name = name,
                TableName = tableName,
                WhereClause = whereClause,
                Level = level,
                LinkColumn = linkColumn,
                Description = description,
                Help = help,
            };
            LoadFields(tab, tabId);
            m_tabs.Add(tab);
        }
    }

    private static HashSet<string> ExistingColumns(string tableName)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var statement = DB.PrepareStatement(
            "SELECT column_name FROM information_schema.columns WHERE table_name = ?", parameters: [tableName.ToLowerInvariant()]);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            if (!reader.IsDBNull(0))
            {
                _ = existing.Add(reader.GetString(0));
            }
        }

        return existing;
    }

    private static string PrimaryKeyColumn(string tableName)
    {
        if (s_primaryKeys.TryGetValue(tableName, out var cached))
        {
            return cached;
        }

        var key = tableName + "_ID";
        try
        {
            using var statement = DB.PrepareStatement(
                "SELECT kcu.column_name FROM information_schema.table_constraints tc "
                + "JOIN information_schema.key_column_usage kcu ON kcu.constraint_name = tc.constraint_name "
                + "AND kcu.table_schema = tc.table_schema AND kcu.table_name = tc.table_name "
                + "WHERE tc.table_name = ? AND tc.constraint_type = 'PRIMARY KEY' ORDER BY kcu.ordinal_position LIMIT 1",
                parameters: [tableName.ToLowerInvariant()]);
            using var reader = statement.ExecuteReader();
            if (reader.Read() && !reader.IsDBNull(0))
            {
                key = reader.GetString(0);
            }
        }
        catch (Exception)
        {
            //	Fall back to the naming convention.
        }

        s_primaryKeys[tableName] = key;
        return key;
    }

    private static void LoadFields(JavaTab tab, int tabId)
    {
        var existing = ExistingColumns(tab.TableName);
        using var statement = DB.PrepareStatement(
            "SELECT f.Name, c.ColumnName, c.AD_Reference_ID, c.AD_Reference_Value_ID, c.FieldLength, f.IsReadOnly, c.IsUpdateable, c.IsMandatory, f.AD_Field_ID "
            + "FROM AD_Field f JOIN AD_Column c ON c.AD_Column_ID = f.AD_Column_ID "
            + "WHERE f.AD_Tab_ID = ? AND f.IsDisplayed='Y' AND f.IsActive='Y' AND c.IsActive='Y' ORDER BY f.SeqNo",
            parameters: [tabId]);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            var label = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
            var column = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
            var referenceId = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
            var referenceValueId = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
            var fieldLength = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
            var isReadOnly = (reader.IsDBNull(5) ? false : string.Equals(reader.GetString(5), "Y", StringComparison.Ordinal))
                             || (reader.IsDBNull(6) ? false : string.Equals(reader.GetString(6), "N", StringComparison.Ordinal));
            var isMandatory = !reader.IsDBNull(7) && string.Equals(reader.GetString(7), "Y", StringComparison.Ordinal);
            var adFieldId = reader.IsDBNull(8) ? 0 : reader.GetInt32(8);
            if (column.Length == 0 || !existing.Contains(column))
            {
                continue;
            }

            var lookupTable = string.Empty;
            var lookupKey = string.Empty;
            var lookupDisplay = string.Empty;
            var isList = referenceId == 17 && referenceValueId > 0;
            if (!isList && referenceId == 18 && referenceValueId > 0)
            {
                //	Table reference: AD_Ref_Table names the referenced table and its key/display columns.
                using var refStatement = DB.PrepareStatement(
                    "SELECT t.TableName, COALESCE(k.ColumnName, ''), COALESCE(d.ColumnName, '') FROM AD_Ref_Table rt "
                    + "JOIN AD_Table t ON t.AD_Table_ID = rt.AD_Table_ID "
                    + "LEFT JOIN AD_Column k ON k.AD_Column_ID = rt.AD_Key "
                    + "LEFT JOIN AD_Column d ON d.AD_Column_ID = rt.AD_Display "
                    + "WHERE rt.AD_Reference_ID = ? AND rt.IsActive='Y' ORDER BY rt.AD_Table_ID LIMIT 1",
                    parameters: [referenceValueId]);
                using var refReader = refStatement.ExecuteReader();
                if (refReader.Read() && !refReader.IsDBNull(0))
                {
                    lookupTable = refReader.GetString(0);
                    lookupKey = refReader.IsDBNull(1) ? string.Empty : refReader.GetString(1);
                    lookupDisplay = refReader.IsDBNull(2) ? string.Empty : refReader.GetString(2);
                }
            }
            else if (!isList && referenceId is 19 or 30 && column.EndsWith("_ID", StringComparison.OrdinalIgnoreCase))
            {
                var candidate = column[..^3];
                if (candidate.Length > 0)
                {
                    var candidateColumns = ExistingColumns(candidate);
                    if (candidateColumns.Count > 0)
                    {
                        lookupTable = candidate;
                        lookupDisplay = candidateColumns.Contains("Name") ? "Name"
                            : candidateColumns.Contains("Value") ? "Value" : string.Empty;
                    }
                }
            }

            if (lookupTable.Length > 0)
            {
                var referenced = ExistingColumns(lookupTable);
                if (lookupKey.Length == 0 || !referenced.Contains(lookupKey))
                {
                    lookupKey = PrimaryKeyColumn(lookupTable);
                }

                if (lookupDisplay.Length == 0 || !referenced.Contains(lookupDisplay))
                {
                    lookupDisplay = referenced.Contains("Name") ? "Name" : referenced.Contains("Value") ? "Value" : string.Empty;
                }

                if (lookupDisplay.Length == 0 || !referenced.Contains(lookupKey))
                {
                    lookupTable = string.Empty;
                }
            }

            tab.Fields.Add(new JavaField(label, column, referenceId, referenceValueId, fieldLength, lookupTable, lookupKey,
                lookupDisplay, isList, isReadOnly, isMandatory, adFieldId));
        }
    }

    private void LoadTab(int index)
    {
        if (index < 0 || index >= m_tabs.Count)
        {
            return;
        }

        //	Remember the selected record of the tab being left (Java GridTab parent link resolves the child rows through it).
        if (m_currentTab >= 0 && m_currentTab != index && m_rowKeys.Count > 0 && m_table.CurrentRow is not null
            && m_table.CurrentRow.Index < m_rowKeys.Count)
        {
            m_tabSelectedKeys[m_currentTab] = m_rowKeys[m_table.CurrentRow.Index];
        }

        m_currentTab = index;
        m_table = m_tables[index];
        if (m_tabbedPane.SelectedIndex != index)
        {
            m_tabbedPane.SelectedIndex = index;
        }

        var tab = m_tabs[index];
        var keyColumn = PrimaryKeyColumn(tab.TableName);
        var select = new List<string> { "t." + keyColumn + "::text" };
        var joins = new List<string>();
        for (var columnIndex = 0; columnIndex < tab.Fields.Count; columnIndex++)
        {
            var field = tab.Fields[columnIndex];
            if (field.IsList)
            {
                var alias = "rl" + columnIndex;
                joins.Add("LEFT JOIN AD_Ref_List " + alias + " ON " + alias + ".AD_Reference_ID = " + field.ReferenceValueId
                          + " AND " + alias + ".Value = t." + field.ColumnName);
                select.Add("COALESCE(" + alias + ".Name, t." + field.ColumnName + ")");
            }
            else if (field.LookupTable.Length > 0)
            {
                var alias = "lk" + columnIndex;
                joins.Add("LEFT JOIN " + field.LookupTable + " " + alias + " ON " + alias + "." + field.LookupKey + " = t."
                          + field.ColumnName);
                select.Add("COALESCE(" + alias + "." + field.LookupDisplay + ", '')");
            }
            else if (field.ReferenceId is 11 or 12 or 13 or 22 or 29 or 37)
            {
                //	Numeric values are read as text (Npgsql overflows reading numeric outside the decimal range as decimal).
                select.Add("t." + field.ColumnName + "::text");
            }
            else
            {
                select.Add("t." + field.ColumnName);
            }
        }

        var filter = string.Empty;
        var parameters = new List<object?>();
        if (tab.WhereClause.Length > 0)
        {
            var where = tab.WhereClause.Replace(tab.TableName + ".", "t.", StringComparison.OrdinalIgnoreCase);
            filter = " AND (" + where + ")";
        }

        if (tab.Level > 0)
        {
            //	Child tab: filter by the selected record of the parent tab (Java GridTab parent link).
            var parentIndex = -1;
            for (var parent = index - 1; parent >= 0; parent--)
            {
                if (m_tabs[parent].Level == tab.Level - 1)
                {
                    parentIndex = parent;
                    break;
                }
            }

            if (parentIndex >= 0 && m_tabSelectedKeys.TryGetValue(parentIndex, out var parentKey)
                && !string.IsNullOrEmpty(parentKey))
            {
                var linkColumn = tab.LinkColumn.Length > 0 ? tab.LinkColumn : PrimaryKeyColumn(m_tabs[parentIndex].TableName);
                filter += " AND t." + linkColumn + "::text = ?";
                parameters.Add(parentKey);
            }
        }

        if (m_activeOnly is { Checked: true })
        {
            filter += " AND t.IsActive='Y'";
        }
        if (m_lastFindQuery is not null && m_lastFindQuery.IsActive()
            && string.Equals(m_lastFindQuery.GetTableName(), tab.TableName, StringComparison.OrdinalIgnoreCase))
        {
            //	Java GridTab.setQuery: the Find restrictions filter the tab rows (table-qualified; the FROM aliases the table as t).
            var findWhere = m_lastFindQuery.GetWhereClause(true);
            if (findWhere.Length > 0)
            {
                filter += " AND " + findWhere.Replace(tab.TableName + ".", "t.", StringComparison.OrdinalIgnoreCase);
            }
        }


        var sql = "SELECT " + string.Join(", ", select) + " FROM " + tab.TableName + " t " + string.Join(" ", joins)
                  + " WHERE 1=1" + filter + " ORDER BY t." + keyColumn + " LIMIT " + RowLimit;

        m_loading = true;
        m_dirty.RemoveAll(entry => ReferenceEquals(entry.Table, m_table));
        _ = m_newRows.RemoveWhere(entry => ReferenceEquals(entry.Table, m_table));
        m_table.SuspendLayout();
        m_table.Columns.Clear();
        m_table.Rows.Clear();
        m_rowKeys.Clear();
        foreach (var field in tab.Fields)
        {
            var width = Math.Clamp((field.FieldLength > 0 ? field.FieldLength : 12) * 8, 70, 300);
            if (field.IsList)
            {
                //	Java VCombo: a list reference (AD_Reference_ID 17) edits through a combo box of the AD_Ref_List names.
                var combo = new DataGridViewComboBoxColumn
                {
                    HeaderText = field.Label,
                    Name = field.ColumnName,
                    Width = width,
                    ReadOnly = field.IsReadOnly,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    FlatStyle = FlatStyle.Flat,
                    DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing,
                };
                foreach (var item in ListNames(field.ReferenceValueId))
                {
                    _ = combo.Items.Add(item);
                }

                _ = m_table.Columns.Add(combo);
                continue;
            }

            if (field.LookupTable.Length > 0 && field.LookupDisplay.Length > 0)
            {
                //	Java VLookup: a Table/TableDir reference edits through a lookup list (here the referenced identifiers).
                var lookupCombo = new DataGridViewComboBoxColumn
                {
                    HeaderText = field.Label,
                    Name = field.ColumnName,
                    Width = width,
                    ReadOnly = field.IsReadOnly,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    FlatStyle = FlatStyle.Flat,
                    DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing,
                };
                foreach (var item in LookupNames(field))
                {
                    _ = lookupCombo.Items.Add(item);
                }

                _ = m_table.Columns.Add(lookupCombo);
                continue;
            }

            if (field.ReferenceId is 15 or 16)
            {
                //	Java VDate: date fields edit through a date picker with the locale short date pattern.
                var dateColumn = new DatePickerColumn
                {
                    HeaderText = field.Label,
                    Name = field.ColumnName,
                    Width = width,
                    ReadOnly = field.IsReadOnly,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    DefaultCellStyle = new DataGridViewCellStyle { Format = field.ReferenceId == 16 ? "g" : "d" },
                };
                _ = m_table.Columns.Add(dateColumn);
                continue;
            }


            var textColumn = new DataGridViewTextBoxColumn
            {
                HeaderText = field.Label,
                Name = field.ColumnName,
                Width = width,
                ReadOnly = field.IsReadOnly,
                SortMode = DataGridViewColumnSortMode.NotSortable,
            };
            if (field.ReferenceId is 11 or 12 or 13 or 22 or 29 or 37)
            {
                //	Java VNumber: numeric fields are right aligned.
                textColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            _ = m_table.Columns.Add(textColumn);
        }

        try
        {
            using var statement = DB.PrepareStatement(sql, parameters);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                m_rowKeys.Add(reader.IsDBNull(0) ? null : reader.GetString(0));
                var values = new object?[tab.Fields.Count];
                for (var columnIndex = 0; columnIndex < tab.Fields.Count; columnIndex++)
                {
                    values[columnIndex] = reader.IsDBNull(columnIndex + 1) ? string.Empty : reader.GetValue(columnIndex + 1);
                }

                _ = m_table.Rows.Add(values);
            }
        }
        catch (Exception exception)
        {
            SetStatus("Query failed: " + exception.Message);
        }

        m_table.ResumeLayout();
        m_loading = false;

        //	Java sets the current cell after the table has its component peer; WinForms' DataGridView throws a reentrancy error when
        //	the cell is set while its handle is being created, so the selection is applied once the handle exists.
        if (m_table.Rows.Count > 0 && m_table.IsHandleCreated)
        {
            m_table.CurrentCell = m_table.Rows[0].Cells[0];
        }

        if (m_tabbedPane.TabPages.Count > index)
        {
            m_tabbedPane.TabPages[index].Text = tab.Name;
        }

        UpdateTitle();
        SetStatus(tab.Name + " - " + m_table.Rows.Count + " rows");
    }

    private void UpdateTitle()
    {
        var ctx = Env.GetCtx();
        ctx[m_windowNo + "|WindowName"] = m_windowName;
        ctx.Remove(m_windowNo + "|DocumentNo");
        ctx.Remove(m_windowNo + "|Value");
        ctx.Remove(m_windowNo + "|Name");
        if (m_currentTab >= 0 && m_currentTab < m_tabs.Count && m_table.CurrentRow is not null && m_table.Rows.Count > 0)
        {
            var tab = m_tabs[m_currentTab];
            var rowIndex = m_table.CurrentRow.Index;
            foreach (var key in new[] { "DocumentNo", "Value", "Name" })
            {
                var columnIndex = tab.Fields.FindIndex(field =>
                    string.Equals(field.ColumnName, key, StringComparison.OrdinalIgnoreCase));
                if (columnIndex >= 0 && rowIndex >= 0 && rowIndex < m_table.Rows.Count)
                {
                    var value = Convert.ToString(m_table.Rows[rowIndex].Cells[columnIndex].Value,
                        System.Globalization.CultureInfo.InvariantCulture);
                    if (!string.IsNullOrEmpty(value))
                    {
                        ctx[m_windowNo + "|" + key] = value;
                    }
                }
            }
        }

        //	Java APanel.getTitle: Env.getHeader (window name, document/value/name and user (role) @ client.org).
        Text = Env.GetHeader(ctx, m_windowNo);
    }

    private void SetStatus(string text) => m_statusBar.SetStatusLine(text);

    /// <summary>Switches to a tab (Java's tab selection).</summary>
    /// <param name="index">the tab index.</param>
    public void SelectTab(int index) => LoadTab(index);

    /// <summary>Runs one Java action command (menu item, toolbar button or keyboard shortcut).</summary>
    /// <param name="action">the Java action command.</param>
    public void PerformAction(string action)
    {
        LastAction = action;
        switch (action)
        {
            case "Refresh":
                LoadTab(m_currentTab);
                SetStatus("ReQuery");
                break;
            case "First":
                SelectRow(0);
                break;
            case "Last":
                SelectRow(int.MaxValue);
                break;
            case "Previous":
                SelectRow((m_table.CurrentRow?.Index ?? 0) - 1);
                break;
            case "Next":
                SelectRow((m_table.CurrentRow?.Index ?? -1) + 1);
                break;
            case "Parent":
                var parent = -1;
                for (var index = m_currentTab - 1; index >= 0; index--)
                {
                    if (m_tabs[index].Level < m_tabs[m_currentTab].Level)
                    {
                        parent = index;
                        break;
                    }
                }

                if (parent >= 0)
                {
                    LoadTab(parent);
                }

                break;
            case "Detail":
                var detail = -1;
                for (var index = m_currentTab + 1; index < m_tabs.Count; index++)
                {
                    if (m_tabs[index].Level == m_tabs[m_currentTab].Level + 1)
                    {
                        detail = index;
                        break;
                    }
                }

                if (detail >= 0)
                {
                    LoadTab(detail);
                }

                break;
            case "Find":
                OpenFind();
                break;

            case "ZoomAcross":
                OpenZoomAcross();
                break;

            case "Multi":
                //	Java aMulti toggles the grid between its normal and its multi-row view.
                if (m_multiToggle is not null)
                {
                    m_multiToggle.Checked = !m_multiToggle.Checked;
                }

                SetStatus(ActionText(action));
                break;
            case "End":
            case "Exit":
                Close();
                break;
            case "New":
                var newRow = m_table.Rows.Add();
                m_newRows.Add((m_table, newRow));
                if (m_table.Rows[newRow].Cells.Count > 0)
                {
                    m_table.CurrentCell = m_table.Rows[newRow].Cells[0];
                }

                SetStatus("New record");
                break;
            case "Save":
                SaveCurrentTab();
                break;
            case "Delete":
            case "DeleteSelection":
                DeleteCurrentRow();
                break;
            case "Ignore":
                //	Java aIgnore "Undo changes": reload the tab, dropping the unsaved edits.
                LoadTab(m_currentTab);
                SetStatus(ActionText(action));
                break;
            case "Help":
            case "Online":
                //	Java CmdHelp: opens the ported Help window with the window help document (GridWindow.getHelpDoc equivalent).
                var helpWindow = new Help(this, Msg.GetMsg(Env.GetCtx(), "Help") + ": " + m_windowName, BuildHelpHtml());
                helpWindow.Show();
                SetStatus(ActionText(action));
                break;

            case "About":
                using (var about = new AboutBox(this))
                {
                    _ = about.ShowDialog(this);
                }

                SetStatus(ActionText(action));
                break;

            default:
                SetStatus(ActionText(action));
                break;
        }
    }

    /// <summary>
    /// The Java <c>GridTab.dataSave</c> slice: inserts the rows added with <c>New</c> (<c>INSERT ... RETURNING pk</c>) and writes the changed cells
    /// of existing rows (<c>UPDATE ... WHERE pk = ?</c>). Mandatory fields of a new row are checked like Java's <c>GridField.isMandatory</c>.
    /// </summary>
    private void SaveCurrentTab()
    {
        var tab = m_tabs[m_currentTab];
        var keyColumn = PrimaryKeyColumn(tab.TableName);
        var existing = ExistingColumns(tab.TableName);
        var types = ColumnTypes(tab.TableName);
        var saved = 0;

        foreach (var entry in m_newRows.Where(e => ReferenceEquals(e.Table, m_table)).ToList())
        {
            var row = m_table.Rows[entry.Row];
            var columns = new List<string>();
            var values = new List<object?>();
            var missing = new List<string>();
            for (var columnIndex = 0; columnIndex < tab.Fields.Count; columnIndex++)
            {
                var field = tab.Fields[columnIndex];
                if (field.IsReadOnly)
                {
                    continue;
                }

                var text = EditText(field, row.Cells[columnIndex].Value);
                if (string.IsNullOrWhiteSpace(text))
                {
                    if (field.IsMandatory)
                    {
                        missing.Add(field.Label);
                    }

                    continue;
                }

                columns.Add(field.ColumnName);
                values.Add(MapEditValue(field, text));
            }

            if (missing.Count > 0)
            {
                SetStatus("Missing mandatory: " + string.Join(", ", missing));
                return;
            }

            var ctx = Env.GetCtx();
            if (existing.Contains("IsActive"))
            {
                columns.Add("IsActive");
                values.Add("Y");
            }

            if (existing.Contains("AD_Client_ID"))
            {
                columns.Add("AD_Client_ID");
                values.Add(Env.GetAD_Client_ID(ctx));
            }

            if (existing.Contains("AD_Org_ID"))
            {
                columns.Add("AD_Org_ID");
                values.Add(Env.GetContextAsInt(ctx, "#AD_Org_ID"));
            }

            var placeholders = string.Join(", ", columns.Select(column => "CAST(? AS " + (types.TryGetValue(column.ToLowerInvariant(), out var type) ? type : "text") + ")"));
            var sql = "INSERT INTO " + tab.TableName + " (" + string.Join(", ", columns) + ") VALUES (" + placeholders + ") RETURNING " + keyColumn;
            try
            {
                var newKey = DB.GetSQLValueEx(null, sql, values.ToArray());
                if (newKey > 0)
                {
                    saved++;
                }
            }
            catch (Exception exception)
            {
                SetStatus("Save failed: " + exception.Message);
                return;
            }
        }

        foreach (var group in m_dirty.Where(e => ReferenceEquals(e.Table, m_table)).GroupBy(e => e.Row))
        {
            var rowIndex = group.Key;
            if (rowIndex < 0 || rowIndex >= m_rowKeys.Count || m_rowKeys[rowIndex] is null)
            {
                continue;
            }

            var sets = new List<string>();
            var values = new List<object?>();
            foreach (var edit in group.GroupBy(e => e.Column).Select(g => g.Last()))
            {
                var field = tab.Fields[edit.Column];
                if (field.IsReadOnly)
                {
                    continue;
                }

                var type = types.TryGetValue(field.ColumnName.ToLowerInvariant(), out var dataType) ? dataType : "text";
                sets.Add(field.ColumnName + " = CAST(? AS " + type + ")");
                var editText = EditText(field, edit.Value);
                values.Add(MapEditValue(field, editText ?? string.Empty));
            }

            if (sets.Count == 0)
            {
                continue;
            }

            var pkType = types.TryGetValue(keyColumn.ToLowerInvariant(), out var keyType) ? keyType : "text";
            values.Add(m_rowKeys[rowIndex]);
            try
            {
                saved += DB.ExecuteUpdate("UPDATE " + tab.TableName + " SET " + string.Join(", ", sets) + " WHERE " + keyColumn + " = CAST(? AS " + pkType + ")", values, null);
            }
            catch (Exception exception)
            {
                SetStatus("Save failed: " + exception.Message);
                return;
            }
        }

        m_dirty.RemoveAll(entry => ReferenceEquals(entry.Table, m_table));
        _ = m_newRows.RemoveWhere(entry => ReferenceEquals(entry.Table, m_table));
        if (saved > 0)
        {
            LoadTab(m_currentTab);
            SetStatus("Saved " + saved + " row(s)");
        }
        else
        {
            SetStatus("No changes");
        }
    }

    /// <summary>Java <c>GridTab.dataDelete</c>: deletes the selected record by its primary key (<c>DELETE ... WHERE pk = ?</c>).</summary>
    private void DeleteCurrentRow()
    {
        var tab = m_tabs[m_currentTab];
        var keyColumn = PrimaryKeyColumn(tab.TableName);
        var rowIndex = m_table.CurrentRow?.Index ?? -1;

        //	Java CmdDelete: ADialog.ask(WindowNo, this, "DeleteRecord?") before the record is deleted.
        if (!ADialog.Ask(m_windowNo, this, "DeleteRecord?", null))
        {
            return;
        }
        if (rowIndex < 0)
        {
            return;
        }

        if (m_newRows.Remove((m_table, rowIndex)))
        {
            m_table.Rows.RemoveAt(rowIndex);
            SetStatus("Deleted (unsaved)");
            return;
        }

        if (rowIndex >= m_rowKeys.Count || m_rowKeys[rowIndex] is null)
        {
            return;
        }

        var types = ColumnTypes(tab.TableName);
        var pkType = types.TryGetValue(keyColumn.ToLowerInvariant(), out var type) ? type : "text";
        var deleted = DB.ExecuteUpdate("DELETE FROM " + tab.TableName + " WHERE " + keyColumn + " = CAST(? AS " + pkType + ")", [m_rowKeys[rowIndex]], null);
        LoadTab(m_currentTab);
        SetStatus(deleted > 0 ? "Deleted" : "Delete failed");
    }

    private static Dictionary<string, string> ColumnTypes(string tableName)
    {
        var types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var statement = DB.PrepareStatement(
            "SELECT column_name, data_type FROM information_schema.columns WHERE table_name = ?", parameters: [tableName.ToLowerInvariant()]);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            if (!reader.IsDBNull(0) && !reader.IsDBNull(1))
            {
                types[reader.GetString(0)] = reader.GetString(1);
            }
        }

        return types;
    }


    /// <summary>
    /// The Java <c>APanel.createMenu</c> key bindings: maps a WinForms key stroke to the Java action command (Java <c>KeyStroke</c> +
    /// <c>AppsAction.setAccelerator</c>): F1 Help, F2 New, Shift+F2 Copy, F3 Delete, F4 Save, F5 Refresh, F6 Find, F7 Attachment,
    /// F8 Multi, F9 History, F11 Report, F12 Print, Shift+Alt+P PrintPreview, Shift+Alt+L Logout, Shift+Alt+X Exit, Alt+X End,
    /// Ctrl+D DeleteSelection, Esc Ignore, Alt+PageUp/PageDown First/Last, Alt+Up/Down Previous/Next, Alt+Left/Right Parent/Detail,
    /// Ctrl+W ShowAllWindow, PrintScreen PrintScreen, Shift+PrintScreen ScreenShot.
    /// </summary>
    /// <param name="keyData">the key stroke.</param>
    /// <returns>the Java action command, or <see langword="null"/> when the stroke is not bound.</returns>
    public static string? ActionForKeys(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        var modifiers = keyData & Keys.Modifiers;
        return key switch
        {
            Keys.F1 => "Help",
            Keys.F2 when modifiers == Keys.Shift => "Copy",
            Keys.F2 => "New",
            Keys.F3 => "Delete",
            Keys.F4 => "Save",
            Keys.F5 => "Refresh",
            Keys.F6 => "Find",
            Keys.F7 => "Attachment",
            Keys.F8 => "Multi",
            Keys.F9 => "History",
            Keys.F11 => "Report",
            Keys.F12 => "Print",
            Keys.P when modifiers == (Keys.Shift | Keys.Alt) => "PrintPreview",
            Keys.X when modifiers == Keys.Alt => "End",
            Keys.X when modifiers == (Keys.Shift | Keys.Alt) => "Exit",
            Keys.L when modifiers == (Keys.Shift | Keys.Alt) => "Logout",
            Keys.D when modifiers == Keys.Control => "DeleteSelection",
            Keys.Escape => "Ignore",
            Keys.PageUp when modifiers == Keys.Alt => "First",
            Keys.PageDown when modifiers == Keys.Alt => "Last",
            Keys.Up when modifiers == Keys.Alt => "Previous",
            Keys.Down when modifiers == Keys.Alt => "Next",
            Keys.Left when modifiers == Keys.Alt => "Parent",
            Keys.Right when modifiers == Keys.Alt => "Detail",
            Keys.W when modifiers == Keys.Control => "ShowAllWindow",
            Keys.PrintScreen when modifiers == Keys.Shift => "ScreenShot",
            Keys.PrintScreen => "PrintScreen",
            _ => null,
        };
    }

    /// <summary>Routes a bound key stroke to its Java action (the WinForms counterpart of Java's InputMap/ActionMap).</summary>
    /// <param name="msg">the message.</param>
    /// <param name="keyData">the key stroke.</param>
    /// <returns>whether the key was handled.</returns>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var action = ActionForKeys(keyData);
        if (action is not null)
        {
            PerformAction(action);
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }


    /// <summary>The text written for an edited cell: dates use the ISO pattern so CAST(? AS date/timestamp) is culture independent.</summary>
    /// <param name="field">the field.</param>
    /// <param name="value">the cell value.</param>
    /// <returns>the text.</returns>
    private static string EditText(JavaField field, object? value)
    {
        if (value is DateTime dateTime && field.ReferenceId is 15 or 16)
        {
            return dateTime.ToString(field.ReferenceId == 16 ? "yyyy-MM-dd HH:mm:ss" : "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        }

        return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
    }


    /// <summary>Maps the text edited in a combo cell back to the stored value (Java editors: MList/VLookup).</summary>
    /// <param name="field">the field.</param>
    /// <param name="text">the edited text.</param>
    /// <returns>the stored value.</returns>
    private static string MapEditValue(JavaField field, string text)
    {
        if (field.IsList)
        {
            return ListValue(field.ReferenceValueId, text);
        }

        if (field.LookupTable.Length > 0 && field.LookupDisplay.Length > 0)
        {
            return LookupValue(field, text);
        }

        return text;
    }

    /// <summary>The identifier list of a lookup reference (Java <c>VLookup</c> list from the referenced table).</summary>
    /// <param name="field">the lookup field.</param>
    /// <returns>the identifiers.</returns>
    private static List<string> LookupNames(JavaField field)
    {
        var names = new List<string>();
        try
        {
            using var statement = DB.PrepareStatement(
                "SELECT DISTINCT " + field.LookupDisplay + " FROM " + field.LookupTable + " WHERE IsActive='Y' AND "
                + field.LookupDisplay + " IS NOT NULL ORDER BY " + field.LookupDisplay + " LIMIT 200");
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                if (!reader.IsDBNull(0))
                {
                    names.Add(Convert.ToString(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
                }
            }
        }
        catch (Exception)
        {
            //	No list available: the column stays the plain displayed identifier.
        }

        return names;
    }

    /// <summary>Maps a lookup identifier back to its key column value (Java <c>VLookup</c> selection).</summary>
    /// <param name="field">the lookup field.</param>
    /// <param name="display">the selected identifier.</param>
    /// <returns>the key value.</returns>
    private static string LookupValue(JavaField field, string display)
    {
        var value = DB.GetSQLValueStringEx(null,
            "SELECT " + field.LookupKey + "::text FROM " + field.LookupTable + " WHERE " + field.LookupDisplay + " = ? LIMIT 1", display);
        return value ?? display;
    }


    /// <summary>The item names of a list reference (Java <c>MList.getElement</c> over AD_Ref_List).</summary>
    /// <param name="referenceId">the AD_Reference_ID.</param>
    /// <returns>the names.</returns>
    private static List<string> ListNames(int referenceId)
    {
        var names = new List<string>();
        using var statement = DB.PrepareStatement(
            "SELECT Name FROM AD_Ref_List WHERE AD_Reference_ID = ? AND IsActive='Y' ORDER BY Name", parameters: [referenceId]);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            if (!reader.IsDBNull(0))
            {
                names.Add(reader.GetString(0));
            }
        }

        return names;
    }

    /// <summary>Maps a list name back to its AD_Ref_List value (Java <c>MList.getValue</c>).</summary>
    /// <param name="referenceId">the AD_Reference_ID.</param>
    /// <param name="name">the selected name.</param>
    /// <returns>the value.</returns>
    private static string ListValue(int referenceId, string name)
    {
        var value = DB.GetSQLValueStringEx(null,
            "SELECT Value FROM AD_Ref_List WHERE AD_Reference_ID = ? AND Name = ? LIMIT 1", referenceId, name);
        return value ?? name;
    }


    private void SelectRow(int row)
    {
        if (m_table.Rows.Count == 0)
        {
            return;
        }

        var target = Math.Clamp(row, 0, m_table.Rows.Count - 1);
        m_table.CurrentCell = m_table.Rows[target].Cells[0];
        SetStatus("Row " + (target + 1) + " of " + m_table.Rows.Count);
    }
}