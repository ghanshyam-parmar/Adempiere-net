# CLIENT_PORT_AUDIT — strict Java-faithful port of zkwebui (final status, 2026-12-28)

Date: 2026-12-28 (latest: parity scan clean except 2 Java-comment false positives; build 0/0; gate GREEN; republish pid 27056;
in-scope C# 70,385 lines vs 94,260 Java lines, ~74.7%)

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

### 2026-12-26 final increments (parity gap closure)

- Core moves: `org.eevolution.grid.Browser` (2101 lines: where/order SQL, testCount, initBrowserData/Table, saveSelection/
  saveResultSelection, selectedRows, delete/updateSelection, getMQuery/keys, exportXLS, BrowserRow) moved from WinForms to
  `ADempiere.Core/Adempiere/Eevolution/Grid/Browser.cs`; `Compiere.Swing.CEditor`, `Adempiere.Controller.Form.BOMDropForm`
  and `BOMDropController` moved to Core too (WinForms originals removed; both projects build).
- `apps/form/WBOMDrop.cs` full port (525 lines): all 18 Java public/protected members (`initForm`, `createSelectionEditor`,
  `createFeature`, `addCheck`, `addQty`, `addUOM`, `enableBOMList`, `clearBOMList`, `updateFeatureCaption`,
  `setBOMListHeaders`, `sizeIt`, `enableConfirmOK`, `showDialog`, `dispose`, `onEvent`, `valueChange`, `getProcessInfo`,
  `setProcessInfo`); explicit `BOMDropForm` impl; widget stand-ins Groupbox/Caption/Radiogroup/Hbox/Vbox/Separator/North/
  South/Center/HtmlBasedComponent; `WEditor : Compiere.Swing.CEditor` (explicit impl + label in form ctor + read-write state
  + `Adempiere.Exceptions.ValueChangeListener` adapter); editor form ctors (WTableDirEditor/WNumberEditor/WYesNoEditor/
  WRadioEditor); ADForm children/size/border/visible + virtual getProcessInfo; Panel/Grid/Borderlayout/EditorBox/NumberBox/
  Combobox surface.
- `org.eevolution.form.WBrowser` rewritten as `WBrowser : Eevolution.Grid.Browser, IFormController, ASyncProcess` (was a
  117-line CustomForm stub): ctor(modal, WindowNo, value, MBrowse, keyColumn, multiSelection, whereClause, isSOTrx),
  `openBrowse`, `init`/`Init`, `statInit`, `initBrowser`, `executeQuery`, `work` (GetSQL -> GetStatement -> ExecuteReader ->
  detail.loadTable -> autoSize, status line/DB count, collapsible search open when empty, default select-all), `selectedRows`,
  `getSelectedRowKeys`, `cmd_zoom`, `cmd_deleteSelection`, `cmd_updateSelection`, `cmd_Zoom`, `cmd_Ok`, `cmd_Cancel`,
  `cmd_Search`, `cmd_Export`, `showBusyDialog`/`hideBusyDialog`, `setupToolBar`, `initComponents`, `reloadDependents`,
  `onEvent`, `getForm`, lockUI/unlockUI/isUILocked/executeASync (+ ASyncProcess), `getPanelParameters` (+ override),
  `setStatusLine`/`setStatusDB`, `onClose`. `WBrowserSearch`: ctors, COLUMNS_1/2, init/validateParameters.
- `WBrowserTable : Listbox, ..., IBrowserTable` (explicit PascalCase -> Java camelCase forwarding, all 28 interface members);
  `Listbox` clearSelection/setFocus/isFocus/setWidth/setHeight/setVflex/setFixedLayout/addEventListener; `Tab`
  addEventListener; `ToolBar` Items/appendChild.
- Parity scan after these changes: **3 missing across 3 files — all scan false positives** (`ValuePreference.addMenu` and
  `WCreateFromShipmentUI.loadShipment` are commented-out Java code; `WSortTab.addItem` is an anonymous inner-class method).
  All real Java `public`/`protected` names in the 331 in-scope files are present.

### 2026-12-26 behaviour-fill batch (commit 80e53cf)

- Full Java-class rewrites (stub or partial -> complete behaviour port): `window/WLocationDialog.cs` (42 -> 751 lines),
  `window/WAccountDialog.cs` (302 -> 1325 lines), `panel/InvoiceHistory.cs` (16 -> 966 lines),
  `panel/InfoPAttributePanel.cs` (22 -> 761 lines). See `docs/CLIENT_PORT_PLAN.md` for the per-class method lists.
- Additive ZK window/widget surface: `Window` children/size/style/border/closable/sizable/maximizable/attributes;
  `ToolBar` orient/style/items; `North` flex; `ConfirmPanel` style + one-arg addActionListener; `Grid` style/getRows;
  `Row` style/Spans; `Rows` appendChild/getChildren; `Separator` setBar; `Listbox` id/mold/rows/multiple/size/selection;
  `Label` tooltip; `Textbox` id; `Button` image; `AutoComplete` combobox surface; `Tabbox/Tab/Tabpanel/Tabpanels/Tabs`
  children; `FDialog` error/warn overloads; `WAccountEditor` uses the Java 3-arg WAccountDialog ctor; `ADForm` /
  `AdempiereWebUI` `new` modifiers for the inherited Window members.
- Size after this batch: 34,149 C# lines in the 331 in-scope files (was 29,610) vs 94,260 Java lines (~36% overall).

### 2026-12-26 behaviour-fill batches 2-3 (commits d279bc6, 3d09c2d)

- Batch 2: `window/ZkReportViewer.cs` (33 -> 2048 lines), `window/WPAttributeDialog.cs` (53 -> 1185),
  `apps/form/WTrialBalance.cs` (33 -> 1395, incl. embedded `org.compiere.apps.form.TrialBalanceDrill`),
  `apps/form/WFactReconcile.cs` (106 -> 1185); list head/foot + popup widget surface (`ListCell`, `ListHead`,
  `ListHeader`, `ListItem`, new `Listfoot`, new `Menuitem`, `Listbox`, `WListbox`, `WEditorPopupMenu`, `Checkbox`,
  `Combobox`, `Hbox`).
- Batch 3: `panel/WAttachment.cs` (38 -> 1125), `apps/wf/WWFActivity.cs` (33 -> 834),
  `apps/form/WArchiveViewer.cs` (18 -> 1149, incl. embedded `org.compiere.apps.form.Archive`),
  `window/WLocatorDialog.cs` (32 -> 694); `AbstractADWindowPanel.onAttachment()` switched to the Java 5-arg
  `WAttachment(windowNo, AD_AttachmentID, AD_Table_ID, record_ID, null)` + toolbar Attachment pressed from
  `tab.HasAttachment()`; additive Tabbox/Row/Label/Datebox/Checkbox members.
- Size after batch 3: **43,754 C# lines** in the 331 in-scope files vs 94,260 Java lines (~46%). Largest remaining stubs
  by size gap: `window/FindWindow.cs` (302 vs 2234 J), `panel/InfoProductPanel.cs` (248 vs 2126), `acct/WAcctViewer.cs`
  (58 vs 1516), `panel/ADTabPanel.cs` (607 vs 1995), `panel/InfoPanel.cs` (1040 vs 2122), `editor/WSearchEditor.cs`
  (310 vs 1206), `component/GridPanel.cs` (469 vs 1184), `apps/form/WPayment.cs` (402 vs 1106),
  `component/WListItemRenderer.cs` (256 vs 955), `panel/InfoBPartnerPanel.cs` (254 vs 864), `apps/form/WAttributeGrid.cs`
  (15 vs 620), `apps/form/WPaySelect.cs` (79 vs 636), `apps/form/WPayPrint.cs` (33 vs 583), `grid/WBPartner.cs` (37 vs 584),
  `panel/LoginPanel.cs` (30 vs 574), `window/InfoSchedule.cs` (56 vs 579), `apps/form/WMatch.cs` (24 vs 547),
  `panel/RolePanel.cs` (38 vs 555).

### 2026-12-28 behaviour-fill batches 4-5 (commits 0039992, 2c37c52)

- `panel/InfoPAttributeInstancePanel.cs`: full 418-line Java port (6-arg ctor, 12-column ASI layout, Show All, shelf-life
  BP SQL, selection -> instance id/name/locator); WPAttributeDialog's reflected 6-arg ctor now resolves.
- Batch 4/5 full ports: `component/WListItemRenderer.cs` (256 -> 885), `apps/form/WPaySelect.cs` (79 -> 1172),
  `apps/form/WPayPrint.cs` (33 -> 926), `apps/form/WAttributeGrid.cs` (15 -> 583), `apps/form/WMatch.cs` (24 -> 1235,
  embedded `Compiere.Apps.Forms.Match`), `window/InfoSchedule.cs` (56 -> 626), `panel/LoginPanel.cs` (24 -> 806),
  `panel/RolePanel.cs` (31 -> 567), `grid/WBPartner.cs` (37 -> 529), plus `WListbox` renderer integration,
  `WLocationEditor` form ctor, `VerticalBox : HtmlBasedComponent`.
- Size after batch 5: **52,343 C# lines** in the 331 in-scope files vs 94,260 Java lines (~56%). Largest remaining stubs
  by size gap: `window/FindWindow.cs` (302 vs 2234 J), `panel/InfoProductPanel.cs` (248 vs 2126), `acct/WAcctViewer.cs`
  (58 vs 1516), `panel/ADTabPanel.cs` (607 vs 1995), `panel/InfoPanel.cs` (1040 vs 2122), `panel/AbstractADWindowPanel.cs`
  (1560 vs 2551), `editor/WSearchEditor.cs` (310 vs 1206), `component/GridPanel.cs` (469 vs 1184),
  `apps/form/WPayment.cs` (402 vs 1106 — needs `PaymentFormController` moved from WinForms), `component/GridTabRowRenderer.cs`
  (222 vs 879), `component/ADTreeFavoriteOnDropListener.cs` (81 vs 709), `panel/InfoBPartnerPanel.cs` (254 vs 864),
  `apps/ProcessPanel.cs` (164 vs 744), `ValuePreference.cs` (40 vs 540), `panel/InfoCashLinePanel.cs` (223 vs 710),
  `desktop/DefaultDesktop.cs` (59 vs 527), `panel/InfoInvoicePanel.cs` (188 vs 652), `window/WEMailDialog.cs` (92 vs 541),
  `panel/WSortTab.cs` (205 vs 647), `window/AboutWindow.cs` (92 vs 533), `panel/InfoGeneralPanel.cs` (65 vs 506),
  `apps/graph/WGraph.cs` (147 vs 584).

### 2026-12-28 continued (commits 91d6057, 0ee9768, 616ae3b, 5edf525, b989868, afd4d17)

- `apps/form/WPayment.cs` full port onto Core `PaymentFormController` (moved from WinForms with `CPaymentEditor`):
  zkInit layout for all five payment-rule panels, dynInit combos, onEvent, saveChanges, processOnline, lockUI/unlockUI,
  CPaymentEditor explicit members.
- `window/WEMailDialog.cs` full port (layout grid, AD_User lookups, set/get fields, attachment, DefaultNotifier queue
  send on OK, valueChange); `Textbox` Visible members; VisibleTextbox nested classes simplified.
- `ValuePreference.cs` full port (start factory, ctor, init grid, dynInit scope rules, explanation, AD_Preference
  delete/insert, context key).
- Browser UI fixes: `AEnv.canAccessInfo` now maps Info* view names to AD_Role.Allow_Info_* tokens (fixes
  `allow_info_infocashline` SQL error when clicking Views); dashboard portal CSS (`.dashhome/.dashcol/.dashpanelitem`
  etc.) + Java-like panel title/body in `NavBarDesktop.razor`; whole-page layout pass (app shell, window tabs, toolbar,
  grid, editor, find/attach panels, accordion, login box, process dialog); removed non-Java `<h2>` window heading.
- Size after this batch: **54,134 C# lines** in the 331 in-scope files vs 94,260 Java lines (~57%). Largest remaining
  gaps: `window/FindWindow.cs` (302 vs 2234), `panel/InfoProductPanel.cs` (248 vs 2126), `acct/WAcctViewer.cs` (58 vs
  1516), `panel/ADTabPanel.cs` (607 vs 1995), `panel/InfoPanel.cs` (1040 vs 2122), `panel/AbstractADWindowPanel.cs`
  (1560 vs 2551), `editor/WSearchEditor.cs` (310 vs 1206), `component/GridPanel.cs` (469 vs 1184),
  `component/GridTabRowRenderer.cs` (222 vs 879), `component/ADTreeFavoriteOnDropListener.cs` (81 vs 709),
  `panel/InfoBPartnerPanel.cs` (254 vs 864), `apps/ProcessPanel.cs` (164 vs 744), `panel/InfoCashLinePanel.cs`
  (223 vs 710), `desktop/DefaultDesktop.cs` (59 vs 527), `panel/InfoInvoicePanel.cs` (188 vs 652),
  `panel/WSortTab.cs` (205 vs 647), `window/AboutWindow.cs` (92 vs 533), `panel/InfoGeneralPanel.cs` (65 vs 506),
  `apps/graph/WGraph.cs` (147 vs 584).

### 2026-12-28 continued (commit 76bae7b: ProcessPanel)

- `apps/ProcessPanel.cs` ported onto the shared Core `ProcessController` (164 -> 762 lines): all three Java
  constructors, grid layout with description North / parameters Center / buttons South, `formatEditor` +
  `configColumns` + `qtyRow`, `setComponentVisibility`, `getComboItem`, `loadQuerySaved`, lock/unlock flow,
  `runProcess` via `ServerProcessCtl`, `process`/`saveOrUpdateParameters`, `afterInit`, `onEvent`, parameter
  save/validation overrides, report print-format and report-type combos, `openResult(MQuery)` -> `AEnv.zoom`.
- Supporting ports: `AEnv.zoom(MQuery)`; `ServerProcessCtl.Run` `LockUI`/`UnlockUI` wiring; `ProcessDialog`,
  `ProcessModalDialog` (now implements `ASyncProcess`) and `WBrowser` adapted to the real panel; component additions
  (columns width, combobox raw text, focus, detach/invalidate/removeChild/listeners, South/North/Window members).
- Size after ProcessPanel: **55,115 C# lines** vs 94,260 Java (~58%). Largest remaining gaps: `window/FindWindow.cs`
  (302 vs 2234), `panel/InfoProductPanel.cs` (248 vs 2126), `acct/WAcctViewer.cs` (58 vs 1516), `panel/ADTabPanel.cs`
  (607 vs 1995), `panel/InfoPanel.cs` (1040 vs 2122), `panel/AbstractADWindowPanel.cs` (1560 vs 2551),
  `editor/WSearchEditor.cs` (310 vs 1206), `component/GridPanel.cs` (469 vs 1184), `component/GridTabRowRenderer.cs`
  (222 vs 879), `component/ADTreeFavoriteOnDropListener.cs` (81 vs 709), `panel/InfoBPartnerPanel.cs` (254 vs 864),
  `panel/InfoCashLinePanel.cs` (223 vs 710), `desktop/DefaultDesktop.cs` (59 vs 527), `panel/InfoInvoicePanel.cs`
  (188 vs 652), `panel/WSortTab.cs` (205 vs 647), `window/AboutWindow.cs` (92 vs 533),
  `panel/InfoGeneralPanel.cs` (65 vs 506), `apps/graph/WGraph.cs` (147 vs 584).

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

- Batch 5 (commit 2c37c52): full solution build 0 warnings / 0 errors; `tools/gate-web.ps1` 154 passed / 0 failed /
  WEB GATE GREEN; parity scan 3 missing (the 3 Java-comment false positives); republished `C:\ADempiereNetServer` and
  restarted hidden server (pid 23524): `/health` 200, `/webclient/` 200. Commit 0039992 (InfoPAttributeInstancePanel) was
  verified build 0/0 and republished as pid 17828.
- Batch 3 (commit 3d09c2d): full solution build 0 warnings / 0 errors; `tools/gate-web.ps1` 154 passed / 0 failed /
  WEB GATE GREEN; parity scan 3 missing (the 3 Java-comment false positives); republished `C:\ADempiereNetServer`,
  restarted hidden server (pid 15628): `/health` 200, `/webclient/` 200. Batch 2 (d279bc6) passed the same checks and was
  republished as pid 27568. Edge CDP is unavailable in this environment now (remote-debug port 9224 closed), so no new
  browser pass; the CDP passes below are from earlier commits and the Razor SPA source is unchanged since.
- Final increment (commit 69b5538): `dotnet build ADempiere.sln -c Release --no-incremental -warnaserror` — 0 warnings /
  0 errors; `tools/gate-web.ps1` — 154 passed, 0 failed, WEB GATE GREEN; republished `C:\ADempiereNetServer` and restarted
  hidden server (pid 2536): `/health` 200, `/webclient/` 200. (Edge CDP was not re-run after this republish — the CDP pass
  below is from the previous republish at commit 18bc689; web-UI source is unchanged since then.)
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

- Method parity scan (`public`/`protected` Java methods, regex over text): **2 absent across 2 files, both scan false positives**
  (was 96/17 before the campaign, 21/6 after WGenForm, 3/3 before this campaign; `WSortTab.addItem` was resolved when WSortTab
  was fully ported): `ValuePreference.addMenu` (commented out in Java) and `WCreateFromShipmentUI.loadShipment`
  (commented-out Java block). All other Java public/protected names are present in the 331 in-scope C# files.
- Behaviour depth is uneven outside the filled classes: many Webui classes are still POCO stand-ins with only state
  properties, and ZK widget rendering / event dispatch is substituted by stand-ins (component classes keep state; Blazor
  Razor components render the served SPA). `WBrowser`/`WBOMDrop` are event-driven by direct method calls, not ZK events.
- Documented substitutions in the final ports: `WBrowser` search criteria grid is not built (WBrowserSearch returns no
  editors, so `getPanelParameters()` is empty and queries use only the browse's own where clause); `WBrowser` process runs
  through `ProcessPanel.process()` (ProcessCtl is WinForms-only); `WBrowser` export logs the file instead of Filedownload;
  `WBOMDrop` `ConfirmPanel` stand-in's buttons are not wired for event dispatch; `WBOMDrop.showDialog` records the message
  via `FDialog.info` (no message box).
- Generic PascalCase component properties (Value, Text, Name, Item(s), Model, Width, Height, …) left as-is: need a symbol-aware pass.
- Behaviour bodies follow Java where the port's API allows; ZK rendering/event plumbing is substituted by Blazor/Razor.
- The served `/webclient/` is the Blazor SPA over `/api/v1/*`; the Webui component classes are currently POCO stand-ins (not on
  the SPA's call path), so these fills improve port fidelity/parity, not the visible SPA (appearance would need the ZK/theme port).

## 6. 2026-12-28 campaign (rounds 207-220) — full-class ports and final verification

- Full-class ports landed in this campaign (each committed with build 0/0, 154 checks, gate GREEN, parity scan unchanged):
  `WDocActionPanel`, `WRecordAccessDialog`, `WMediaDialog`, `WPAttributeInstance`, `AEnv` behaviour fill (+ `DB.IsSOTrx`),
  `AbstractADTab` (with `IADTab`/`CompositeADTab`/`ADTabPanel` alignment), `ListPanel` (+ `ISclassComponent` on
  `HtmlBasedComponent`/`Listbox`/`Borderlayout`, `Paging` total/detailed), `FDialog`, `InvoicePrint` (+ `Clients` stand-in),
  `WSearchEditorAutoComplete` + `AutoCompleter` (+ `MColumn.IsIdentifier/IsSelectionColumn`), `ADForm` (window registration,
  class-name translation, `openForm`; `Window.ContentSclass`), `StatusBarPanel` (+ `Compiere.Apps.IStatusBar`, `Image`,
  `Label.addEventListener`), `WDeleteEntity` (controller moved to Core; ZK tree stand-ins `Tree`/`Treechildren`/`Treecols`/
  `Treecol`/`Treecell`, `Treeitem` value/label/parent, `Checkbox(label)`), `WTreeMaintenance` (controller moved to Core;
  `SimpleTreeModel` completed: getPath/isLeaf/getChildCount, MTreeNode-id find, render, initADTree; Tree model
  materialisation/renderItemByPath/selection; `Listbox(KeyNamePair[])`, `Button.setSrc`, `Space`/`East`),
  `SimpleFavoriteTreeModel` (`MTreeNode.GetName`, `Window` Left/Top, `Treecell(label,image)`, favorites drop listener
  windowNo), `DPRecentItems` (`Window` tooltip, `ToolBar` height/tooltip/ctors, `ToolBarButton(label,image)`+droppable/style,
  `Tree` multiple/fixedLayout/setClass, `Panelchildren`).
- Final verification (commit b420c9a, docs refresh on top):
  - `dotnet build ADempiere.sln -c Release --no-incremental -warnaserror` — **0 warnings / 0 errors**.
  - `tools/gate-web.ps1` — **154 passed / 0 failed, WEB GATE GREEN** (login stage 0 200/42 languages, stage 2 token ok,
    `/api/v1/menu` 19 top-level items; DB-backed lookup path unchanged and previously verified in e1093dd, canAccessInfo fix
    616ae3b).
  - Parity scan — **2 missing across 2 files** (both Java-comment false positives listed in section 5); 331/331 files,
    paths/namespaces/file names aligned, 0 old namespaces, 0 bundles.
  - In-scope C# lines **70,385** vs Java **94,260** (~74.7%) after the campaign (started the campaign at ~64.7k / ~69%).
  - Republished `C:\ADempiereNetServer` and restarted the hidden server (pid 27056): `/health` 200, `/webclient/` 200.
  - Edge CDP was unavailable in this environment during the campaign (no listening remote-debug port / Edge not running),
    so the browser pass could not be re-run; the earlier CDP passes (login, 662 menu items, home panels, Menu window 100
    rows, tabs, editor 18 rows, Find 33/33, DB lookup search) remain the last browser evidence and the Razor SPA source was
    not changed by these Webui port commits.
- Remaining gaps at the cap (unchanged in kind, reduced in count): behaviour depth is still uneven — the largest remaining
  partial classes by Java-vs-C# line gap are `FindWindow` (2234→302), `InfoProductPanel` (2126→260), `WAcctViewer`
  (1516→58), `ADTabPanel` (1995→612), `AbstractADWindowPanel` (2551→1567), `WSearchEditor` (1206→310), `GridPanel`
  (1184→469), `GridTabRowRenderer` (879→222), `ADTreeFavoriteOnDropListener` (709→85), `InfoPanel` (2122→1684),
  `WListbox` (1456→1039), `AdempiereWebUI` (475→80), `NumberBox` (500→129), `DynamicDashBoard` (553→194), `CWindowToolbar`
  (710→360), `WPAttributeEditor` (457→108), `NewPassPanel` (361→32), `WLocatorEditor` (526→220), `WEditor` (752→449),
  `ZkJRViewer` (335→39, JasperPrint not ported), `GridTabListItemRenderer` (376→83), `WCreateFromStatementUI` (332→47),
  `WStocktake` (285→23), `TabbedDesktop` (353→92), `WMerge` (299→40), `WTrxMaterial` (285→28), `ConfirmPanel` (574→321),
  `ListModelTable` (396→148), `SMJReportViewer` (285→41), `TreeSearchPanel` (289→46), `ADWindowPanel` (289→48),
  `AEnv` (793→553), `UserPanel` (255→16), `WReport` (273→39). ZK DOM rendering/event dispatch is substituted by the ported
  component stand-ins and the Blazor SPA; some classes (e.g. WTrxMaterial/WStocktake forms) still depend on WinForms-only
  controllers (TrxMaterial/Stocktake not yet moved to Core).
- The goal is **not** marked complete at this cap: the whole-tree strict objective (every class at full Java behaviour depth,
  browser re-verification) is not fully achieved; this audit records the honest final state.
