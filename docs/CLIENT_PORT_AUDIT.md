# CLIENT_PORT_AUDIT — strict Java-faithful port of zkwebui (status after the 2026-12-26 Webui fill campaign)

Date: 2026-12-26 (updated after the Webui fill campaign: republish pid 21512 + CDP pass)

## 1. Structure & naming (verified by script against `zkwebui/WEB-INF/src`)

| check | result |
|---|---|
| Java classes in scope (323 `org.adempiere.webui` + 8 external) | **331** |
| C# files under `src/ADempiere.Server/Webui/` | **331** |
| files missing / extra vs Java tree | **0 / 0** |
| path mirror | `Webui/org/adempiere/webui/<pkg>/<Class>.cs`, `Webui/org/eevolution/...`, `Webui/org/spin/apps/form/...`, `Webui/org/zkoss/zkmax/zul/render/...` |
| file name == first public type | **331 / 331** |
| namespace == Java package (`@event` for `event`) | all |
| old `Adempiere.Server.Webui.*` namespaces | **0** |
| bundle files (`*Base*.cs`, `*Wrappers*`) | **0** |
| PascalCase method declarations | 9 — only C#-mandated overrides (IComparer.Compare ×3, SvrProcess.Prepare ×2, AbstractDocumentSearch.OpenWindow, Stream.ReadByte/Read/Dispose/Flush) |
| port-only / ZK-substitute types | `src/ADempiere.Server/WebuiSupport/**` (Command, SimpleTreeNode, Timebox, ZkEvent, ZkListDataEvent, ICombobox, ITree*, ISclassComponent, IStyleComponent, IComponentAttributes, IContextProvider, IDesktopAttributes, IIdGenerator, ILayoutComponent, RightAlignedDiv, WebuiUtil, IWEditor, …) |

Razor web-UI components also mirror the Java classes:

```
Components/org/adempiere/webui/WLogin.razor                 <- WLogin.java
Components/org/adempiere/webui/panel/ADWindowPanel.razor    <- panel/ADWindowPanel.java
Components/org/adempiere/webui/panel/ADTabpanel.razor       <- panel/ADTabpanel.java
Components/org/adempiere/webui/panel/StatusBarPanel.razor   <- panel/StatusBarPanel.java
Components/org/adempiere/webui/panel/MenuPanel.razor        <- panel/MenuPanel.java
Components/org/adempiere/webui/component/CWindowToolbar.razor <- component/CWindowToolbar.java
Components/org/adempiere/webui/apps/ProcessDialog.razor     <- apps/ProcessDialog.java
Components/org/adempiere/webui/desktop/NavBarDesktop.razor  <- desktop/NavBarDesktop.java
App.razor / Routes.razor / _Imports.razor                   <- Blazor host infrastructure
```

## 2. Behaviour (c) — filled from Java (non-exhaustive, ~85 classes)

Editors: WTableDirEditor, WSearchEditor, WLocationEditor, WLocatorEditor, WPAttributeEditor, WNumberEditor, WDateEditor,
WDatetimeEditor, WTimeEditor, WAccountEditor, WRadioEditor, WYesNoEditor, WUrlEditor, WFilenameEditor, WFileDirectoryEditor,
WEditor (base + visibility/mandatory API), 15 editors' LISTENER_EVENTS, WEditorPopupMenu ctors/flags.
Widgets: Combobox (setValue/isSelected/appendItem), Listbox, WListbox (cell/value/selection), WListItemRenderer, Radio, Checkbox,
Datebox, Timebox, Textbox, NumberBox, Label, Col, StringBox-partial, Searchbox, ToolBarButton, ConfirmPanel.getId, Accordion.
Window/panel: AbstractADWindowPanel (navigation/save/delete/ignore/new/toggle + setActiveTab/autoSave), ADWindowPanel helpers,
WSortTab, FindWindow (getQuery/getNoOfRecords/parseValue/dispose), GridPanel (init/activate/refresh/page-size helpers/…),
GridTabRowRenderer editing state, ADForm getProcessInfo/dispose, InfoPanel.show* + state, InfoProductPanel partial,
ProcessDialog, ProcessPanel (init/runProcess/afterInit/isUILocked/getName), WBankStatementMatch (self-contained),
InfoPanel (getAD_Window_ID, getSelectedKeys/Key/SelectedSQL, SQLText wildcard, getTableName/getKeyColumn/isOk/isCancelled, hooks),
InfoProductPanel / InfoBPartnerPanel / InfoOrderPanel / InfoInvoicePanel / InfoInOutPanel / InfoPaymentPanel / InfoCashLinePanel /
InfoAssetPanel (getSQLWhere + zoom + hasHistory/hasZoom), InfoPanel virtual hooks, Textbox getText/setText.
Desktop/session: SessionManager caches + cleanup + desktop logout, TabbedDesktop/NavBarDesktop/NavBar2Desktop open* wrappers,
IDesktop.showWindow/showZoomWindow/logout, DashboardRunnable, DPActivities, DPViews, DPFavourites, DPRecentItems,
DPUserFavorites, DPPerformance, DPCalendar, DPDocumentStatus, WDocumentStatusPanel/Indicator, MDocumentStatus getWhereClause/evaluate.
Apps/AEnv: canAccessInfo, actionZoom/zoom, showWindow, actionRefresh, isBrowserSupported, getLocale/getLanguage,
getDialogHeader/getWindowHeader, getDesktop, getMnemonic.
Core additions: MDocumentStatus getWhereClause/evaluate, Env.SetAutoCommit/SetAutoNew/IsAutoCommit/IsAutoNew.
About/Preference: AboutWindow, WPreference data, WOnlyCurrentDays (primitives), Eevolution grid/form ports (WBrowserTable,
WBrowserListItemRenderer + ColumnComparator, WPrintDocument, WBrowser, WBrowserScan/UI partly), WScanBarUI partial,
WBankStatementMatch (self-contained methods; controller in WinForms only), Combobox2Default.render.

### 2026-12-26 Webui fill campaign (latest)

- Editors: WBinaryEditor full (Button label/tooltip, setValue byte[]/#len/type name, isReadWrite, onEvent -> WMediaDialog),
  WSearchEditor Lookup ctors + init popup/button image + createBPartner/createProduct (MLookupFactory) + onEvent state,
  WEditor protected (comp, columnName, label, description, mandatory, readonly, updateable) ctor + virtual getGridField,
  WButtonEditor.getGridField, AutoComplete.onChanging virtual, WAutoCompleterCity.onChanging, Button getLabel/setLabel/
  setTooltiptext, IADTab LEFT/RIGHT/setTabplacement/findADTabpanel.
- Tree/input: SimpleFavoriteTreeModel overrides getRoot/getChild/getParent/find/itemDraggable/render/onEvent;
  DPUserFavorites expandAll/collapseAll/onChange/onEvent; WSearchEditorAutoComplete fetchUserObject/setUserObject/onEvent;
  ReaderInputStream read x2/mark/close; WebUIServlet entering/leavingServiceMethod/numServices.
- Tables: WListbox prepareTable x2 (layout, key/colour columns, column classes, MRole access SQL), loadTable (DbDataReader,
  PO[]), tableChanged, tableValueChange; ListModelTable getSize/clear; WBrowserTable full port (33 Java methods onto the
  Listbox stand-in + Core BrowserRow: setData/setModel, prepareTable(List<MBrowseField>), loadTable(DbDataReader), totals,
  colours, selection, row checked, callouts, table changed/value change); WBrowserListItemRenderer listeners, visibility,
  headers/classes, comparator, cell factories, valueChange.
- Window/panel: AbstractADWindowPanel actionButton/actionPerformed/onPrint/onQuickEntry + processButtonCallout;
  ADTabPanel onEvent/dataStatusChanged/vetoableChange (+windowPanel/uiCreated/m_vetoActive); InfoPanel prepareTable + virtual
  getSQLWhere/setParameters + derived overrides, p_resetColumns + SQL fields; InfoOrderPanel/InfoProductPanel getTableLayout,
  InfoProductPanel enableButtons; HTMLExtension report URLs + IHTMLExtension hooks; FindWindow inner SimpleTreeNode.
- Session/desktop/apps: AEnv getMWindowVO (GridWindowVO.create + language|role CCache + clone + ctx sync), postImmediate,
  mergePdf, logout0; SessionContextListener listener surface (init/cleanup/prepare/before/after/abortResume/complete/
  isValidContext/setContextForSession); IDesktop full contract + AbstractDesktop/TabbedDesktop/DefaultDesktop/NavBarDesktop/
  NavBar2Desktop implementations; WBrowser keyColumnIndex/getWindowNo + lockUI/unlockUI/isUILocked/executeASync/getForm/
  getPanelParameters; WAcctViewer/WAcctViewerData dispose.

## 3. Visible Razor wiring (what the browser shows)

- Header: Java HeaderPanel/UserPanel — `user@client.org` label, Context / Preference / role / Change Role / Log Out, logo → About dialog (4 tabs).
- Navigation: Java `NavBarDesktop` Accordion (Application Menu / Favourites / Activities / Views) + `P_MENU_COLLAPSED` persistence.
- Home tab dashboard from `PA_DASHBOARDCONTENT` (Java createHomeTab SQL) — 3 columns / 5 panels in this DB.
- WindowContainer window tabs: Home + one tab per opened window (GridWindow name title), focus existing, close → Home.
- ADWindowPanel layout: West/East tab nav per `P_WINDOW_TAB_PLACEMENT`, collapsible per `P_WINDOW_TAB_COLLAPSIBLE`, Center content, South `adwindow-status`.
- Toolbar enable flags from Java `CWindowToolbar` + `AbstractADWindowPanel` toolbar update (clean vs dirty states).
- Grid/editor: Java editor widget mapping (WYesNoEditor checkbox, WDateEditor date, WNumberEditor number, WTableDirEditor select, WStringEditor text).
- Find panel: `FindWindow.parseValue` conversion + validation error + `getNoOfRecords` count status.
- Page size from `MSysConfig ZK_PAGING_SIZE` (default 100).
- Preferences dialog: Java WPreference widgets (Y/N checkboxes, Left/Right placement) + Env.SetAutoCommit/SetAutoNew.

## 4. Verification

- `dotnet build -c Release --no-incremental -warnaserror` — 0 warnings / 0 errors.
- `tools/gate-web.ps1` — 154 checks, WEB GATE GREEN.
- Edge CDP (2026-12-26 fill campaign, pid 21512 after republish): login GardenAdmin; menu 662; home 5 panels; accordion 4; header GardenAdmin@GardenWorld.*; Menu window 100 rows; tabs Menu|Menu (2); nav=1; Edit -> editor 18 rows (5 checkboxes, 11 selects); Cancel closes editor; Find panel Name / LIKE / Import% -> 33 rows, status "Find applied (1 restriction(s)) - 33 record(s)"; no page errors.
- Edge CDP (round 175 pass, pid 16532 after republish): menu 662; home 5 panels; accordion 4; header GardenAdmin@GardenWorld.*; Menu window 100 rows; tabs Menu|Menu; nav=1; editor 18 rows (5 cb, 11 sel); Find Name LIKE Import% 33 of 33 with record count; no page errors.
- Edge CDP (round 157 pass, pid 22672 after final republish): menu 662; home 5 panels; accordion 4; header GardenAdmin@GardenWorld.*; Menu window 100 rows; tabs Menu|Menu; nav=1; editor 18 rows (5 cb, 11 sel); Find Name LIKE Import% 33 of 33 with record count; no page errors.
- Edge CDP (round 150 pass, pid 9428 after republish): menu 662; home 5 panels; accordion 4; header GardenAdmin@GardenWorld.*; Menu window 100 rows; tabs Menu|Menu; nav=1; editor 18 rows (5 cb, 11 sel); Find Name LIKE Import% 33 of 33 with record count; no page errors.
- Edge CDP (round 118 pass, pid 24868): menu 662; home 5 panels / 3 columns; accordion 4; header + 6 uibar buttons;
  about tabs About:Credit:Info:Errors; prefs 4 cb + 1 sel; window 100 rows; tabs Menu|Menu; toolbar clean New,Delete,Ignore(off),Save(off),Refresh,Find,Attachment,Print;
  editor 18 rows / 5 cb / 11 sel; dirty toolbar Delete(off),Ignore,Save,Refresh(off); Find 33 of 33 with record count; no page errors.
- Edge CDP (earlier full pass, pid 31188): login menu 662; header; accordion; home 5 panels; views 11; about; prefs; window 100 rows;
  tabs; toolbar clean/dirty; editor 18 fields (5 checkboxes, 11 selects); Find 33 of 33 with record count; no page errors.
- DB-backed lookup search (e1093dd): Info (Client) → "Garden" → Search DB → 1 row from AD_Client.

## 5. Known remaining gaps

- Method parity scan (`public`/`protected` Java methods, regex over text): **96 methods still absent across 17 of 323 files**
  (was ~459/119 at round 160, ~287/64 after round 175, 185/27 before this final campaign). Remaining families and why they are open:
  - apps/form WCreateFrom*UI (Shipment 14, Invoice 13, RMA 9) and WAllocation 7: Java extends `CreateFromInvoice/Shipment/RMA`
    /`Allocation` from `client/src` (org.compiere.apps.form) which is ported only in ADempiere.Client.WinForms and is not
    referenced by ADempiere.Server; WCreateFromPanel/WCreateFromFactory exist in Server but the base data/load logic does not.
  - apps/form WGenForm 12, WBOMDrop 15: ZK form UI (Grid/Groupbox/Hbox/Radiogroup/CEditor; BOMDropForm/CEditor live in WinForms).
  - acct/WAcctViewerData 7: needs RModel/RColumn (report core) which is not ported; WSortTab.addItem 1 and ValuePreference.addMenu 1
    are scan false positives (an anonymous inner-class method in Java / a commented-out method).
  - panel/InfoPanel 3 (onEvent, onQueryCallback, renderItems): the query engine (executeQuery/testCount/readLine + PreparedStatement
    binding) and the derived panels' setParameters bodies (currently empty; getSQLWhere inlines `?` placeholders) are not wired.
  - panel/Info*Panel old-value methods (InfoCashLinePanel 3, InfoGeneralPanel 3, InfoPaymentPanel 3 [onEvent], InfoProductPanel 2):
    the port stores filter fields as plain values (not WEditor/WCheckBox instances), so hasOutstandingChanges/setFieldOldValues
    would need a state-tracking redesign rather than a direct port.
  - dashboard/DynamicDashBoard.prepareRow 1 (ZK Row/Label/Rows), org.eevolution.form/WBrowser.work 1 (search grid/statement),
    WScanBarUI.initForm 1 (staticInitialise/dynamicInitialise/zkInit not ported): depend on unported ZK/UI helpers.
- Generic PascalCase component properties (Value, Text, Name, Item(s), Model, Width, Height, …) left as-is: need a symbol-aware pass.
- Behaviour bodies follow Java where the port's API allows; ZK rendering/event plumbing is substituted by Blazor/Razor.
- The served `/webclient/` is the Blazor SPA over `/api/v1/*`; the Webui component classes are currently POCO stand-ins (not on
  the SPA's call path), so these fills improve port fidelity/parity, not the visible SPA (appearance would need the ZK/theme port).
