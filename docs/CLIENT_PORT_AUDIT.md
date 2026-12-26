# CLIENT_PORT_AUDIT — strict Java-faithful port of zkwebui (status after round 160)

Date: 2026-12-26 (updated after round 175: republish pid 16532 + CDP pass)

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

- Method parity scan (`public`/`protected` Java methods): **~459 methods still absent across 119 of 323 files** (mostly the ZK
  widget/render/event surfaces: InfoPanel internals, ADTabPanel, GridTabRowRenderer render, CWindowToolbar key maps, Info*Panel SQL,
  WListItemRenderer render, StringBox delegations, most Info panels, WAttachment, WBankStatementMatch controller logic).
- Generic PascalCase component properties (Value, Text, Name, Item(s), Model, Width, Height, …) left as-is: need a symbol-aware pass.
- Behaviour bodies follow Java where the port's API allows; ZK rendering/event plumbing is substituted by Blazor/Razor.
