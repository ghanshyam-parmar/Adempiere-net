# ADempiere Swing Client → WPF (C#) Migration Plan

> **Historical (superseded).** This was the original WPF/ViewModel plan. The client that was actually built and verified is
> `ADempiere.Client.WinForms` — a direct port of the Swing classes onto `ADempiere.Core` with no ViewModel/service layer. On
> 2026-12-15 `ADempiere.Client.Core`, `ADempiere.Web`, `ADempiere.Client.Checks` and `ADempiere.Client.LoginSmoke` were removed
> because Java has no counterpart; see `CLIENT_PORT_PLAN.md` (2026-12-15) and `PORT_CONTEXT.md` for the current state.

**Scope:** `\adempiere\client\src` — 430 Java files, 147,179 lines.
**Target:** a new WPF desktop shell (`ADempiere.Client.Wpf`, `net8.0-windows`) over a WPF-free
`ADempiere.Client.Core` (ViewModels/Services) that consumes the **already-ported** domain layer in
`src/ADempiere.Core`.

**Companion artifact:** `docs/wpf-client-migration-matrix.csv` — one row per Java file with measured
metrics (lines, Swing/AWT imports, SQL statements, listener count, SwingWorker/Timer count), the proposed
WPF target and a complexity rating. Everything in the tables below is derived from that matrix and from
reading the sources; no file was assumed.

---

## 0. Measured baseline (audit evidence)

| Metric | Value |
| --- | --- |
| Java files in `client/src` | 430 |
| Total lines | 147,179 |
| Files importing `javax.swing` or `java.awt` | **301 of 430** (70 %) |
| `javax.swing` imports | 1,357 |
| `java.awt` imports | 1,539 |
| Swing-free files (pure logic, port as-is) | **129** |
| Raw SQL statements in client code (`DB.prepareStatement/…`) | **170 in 70 files** |
| Listener methods that call `save/saveEx/delete` | 7 |
| Listener methods that execute SQL directly | **0** |
| `SwingWorker` usages | 13 |
| `new Runnable` / anonymous `ActionListener` | 17 / 16 |
| `new Timer` | 5 |
| Complexity split (my rating) | High 56 · Medium 159 · Low 215 |
| Look & feel / Beans / locale classes that need **no** port | ≈ 109 files (77 `plaf` across both plaf packages, 30 `ALoginRes_*`, 2 `*BeanInfo`) |

### 0.1 What already exists on the C# side (crucial)

The metadata-driven model layer the Swing client binds to **is already ported** and API-compatible:

| Ported C# type | Source Java | Role in the client |
| --- | --- | --- |
| `Compiere.Model.GridWindow` | `org.compiere.model.GridWindow` | window-level model |
| `Compiere.Model.GridTab` | `GridTab` | tab model: rows, current row, queries |
| `Compiere.Model.GridField` | `GridField` | field model: value, lookups, display logic |
| `GridWindowVO` / `GridTabVO` / `GridFieldVO` | same | dictionary value objects produced by `GridWindowVO.create` |
| `GridTable` | `GridTable` | row data + column metadata for the grid |
| `MTab` / `MField` / `MTable` / `MColumn` | same | dictionary |
| `MLookup` (`Compiere.Model.Lookup`) | `MLookup` | lookup data source |
| `MQuery` | `MQuery` | query/where-clause model |
| `Env`, `MSession`, `ProcessInfo` | same | context, session, process descriptor |

**Consequence:** `APanel`/`GridController` do not need a new metadata abstraction; the WPF renderer binds to the
same `GridTab`/`GridField` objects Swing binds to. `ProcessCtl` is the only client-side process driver still
missing (a `ProcessRunner` service in C# replaces it, calling the ported `ProcessInfo`).

---

## 1. Architecture & Dependency Audit

### 1.1 Layer map of the Swing client (what the audit found)

```
┌──────────────────────────────────────────────────────────────────────────────┐
│ L5  Shell chrome      AStart, ALogin, AMenu, AWindow, CFrame, AEnv,          │
│                       WindowManager, WindowMenu, StatusBar, ATask            │
├──────────────────────────────────────────────────────────────────────────────┤
│ L4  Screens           APanel (dynamic window)  ·  Info* (search)  ·          │
│                       apps/form/* (57 hardcoded forms)  ·  apps/wf/*          │
├──────────────────────────────────────────────────────────────────────────────┤
│ L3  Grid/editor       VPanel, VTabbedPane, VTable, VSortTab, GridController, │
│                       grid/ed/* (59 editors: VLookup, VNumber, VDate, …),     │
│                       minigrid/MiniTable, grid/tree/VTreePanel               │
├──────────────────────────────────────────────────────────────────────────────┤
│ L2  Widgets/styles    org.compiere.swing/* (33), org.compiere.plaf/* (64),    │
│                       org.adempiere.plaf/* (13)                              │
├──────────────────────────────────────────────────────────────────────────────┤
│ L1  Client services   AEnv (window mgr, zoom, GridWindowVO cache, workflow),  │
│                       ProcessCtl/ProcessController, ADialog, Waiting,         │
│                       AppsAction, SwingWorker, PrintScreenPainter             │
├──────────────────────────────────────────────────────────────────────────────┤
│ L0  Domain/model      GridWindow/GridTab/GridField/VO, MLookup, MQuery, Env,  │
│                       MSession, ProcessInfo      ← ALREADY IN C#              │
└──────────────────────────────────────────────────────────────────────────────┘
```

### 1.2 Swing/AWT dependency inventory

**By package** (files / Swing+AWT imports):

| Package | Files | Lines | Swing+AWT | Disposition |
| --- | --- | --- | --- | --- |
| `org.compiere.plaf` | 64 | — | very high (e.g. `AdempiereTabbedPaneUI` 3,234 L: 19+17 imports) | **Discard** — WPF-UI/Fluent theme |
| `org.adempiere.plaf` | 13 | — | high (`CompiereColor` 1,258 L, `PLAFEditor` 609 L) | **Discard** (keep colour-model concept as resource) |
| `org.compiere.swing` | 33 | — | high (`CComboBox` 1,009, `CColumnControlButton` 891, `CTable` 756) | **Restyle** into XAML control templates |
| `org.compiere.grid.ed` | 59 | — | medium-high (per-cell editor) | **Rewrite** as WPF editor controls + VMs |
| `org.compiere.apps` | 86 | — | medium (`APanel` 13+13, `AEnv` 10+10, `ALogin` 967 L) | **Rewrite** as Shell/Window VMs |
| `org.compiere.apps.search` | 25 | — | high (`Find` 21+15, `Info` 13+9, `InfoProduct` 1,973 L) | **Rewrite** as Info VMs (one base + subclasses) |
| `org.compiere.apps.form` | 48 | — | mixed | **Rewrite** as form VMs/views |
| `org.compiere.grid` | 17 | — | high (`GridController` 1,583 L, `VPanel` 738, `VPayment` 947) | **Rewrite** as Grid host VM |
| `org.compiere.minigrid` | 7 | — | high (`MiniTable` 2,066 L) | **Rewrite** as one reusable MiniGrid control |
| `org.compiere.grid.tree` | 5 | — | high (`VTreePanel` 1,231 L) | **Rewrite** as TreePanel control |
| `org.compiere.print` | 6 | — | high (`Viewer` 1,624 L) | **Rewrite** over the ported PDF writer |
| `org.compiere.report.core` | 8 | — | medium | **Rewrite** report VMs |
| `org.adempiere.controller*` | 10 | 4,500 | **0** (swing-free!) | **Port almost verbatim** as VMs |
| `org.adempiere.apps.graph` | 8 | — | low-medium | **Rewrite** with a charting package |
| `org.adempiere.apps.wf` | 7 | — | medium (`WFActivity` 824 L) | **Rewrite** workflow inbox |
| `org.compiere.install` | 5 | — | medium | **Rewrite** setup wizard (last) |
| `org.eevolution.grid` | 4 | — | medium (`Browser` 1,746 L) | **Rewrite** warehouse browser |

**By widget** (instantiation counts across the client — the actual UI vocabulary to re-create):

| Swing | Count | WPF replacement |
| --- | --- | --- |
| `BorderLayout` / `GridBagLayout` / `FlowLayout` / `GridLayout` | 851 / 164 / 141 / 45 | XAML `Grid`/`DockPanel`/`StackPanel`/`WrapPanel` |
| `JLabel` | 336 | `TextBlock` (or `Label` with `Target`) |
| `JScrollPane` | 234 | `ScrollViewer` (built into controls) |
| `JButton` | 204 | `Button` (styled `CButton` template) |
| `JPopupMenu` / `JMenu` / `JMenuItem` | 115 / 46 / 26 | `ContextMenu` / `Menu` / `MenuItem` |
| `JComboBox` | 112 | `ComboBox` (`CComboBox` template) |
| `JFileChooser` | 107 | `Microsoft.Win32.OpenFileDialog/SaveFileDialog` |
| `DefaultTableModel` / `JTable` / `TableColumn` | 106 / 84 / 47 | `DataGrid` + generated columns (dynamic windows), `ICollectionView` for sorting/filtering |
| `JCheckBox` / `JRadioButton` | 98 / — | `CheckBox` / `RadioButton` |
| `JTextField` / `JPasswordField` | 86 / 16 | `TextBox` / `PasswordBox` |
| `JFrame` / `JDialog` | 86 / 61 | `Window` (shell) / `Window` + `ContentDialog` (WPF-UI) |
| `JTabbedPane` | 80 | `TabControl` |
| `JOptionPane` | 78 | `ContentDialog` / toast service (no modal for info) |
| `JPanel` | 76 | `UserControl` / `ContentControl` |
| `JSplitPane` | 59 | `GridSplitter` |
| `JTextArea` / `JEditorPane` | 42 / 23 | `TextBox` (multiline) / `RichTextBox` or WebView2 |
| `JTree` | 29 | `TreeView` with `HierarchicalDataTemplate` |
| `TableCellRenderer` / `ListCellRenderer` | 29 | `DataTemplate` / `CellTemplate` |
| `SwingWorker` / `Timer` / `Runnable` | 13 / 5 / 17 | `async/await` + `Task.Run` / `DispatcherTimer` / `Task` |

### 1.3 Business logic and SQL found inside the UI layer

Two distinct problems were measured:

**(a) Listener-embedded persistence — small but real (7 sites).** No listener runs raw SQL, but these listener
methods mutate and save models inline, which must move into commands → services:

| File | Listener | Line | What it does |
| --- | --- | --- | --- |
| `apps/VAssignmentDialog` | `actionPerformed` | 235 | saves the assignment model |
| `apps/VImageDialog` | `actionPerformed` | 172 | writes image bytes to the record |
| `plaf/CompiereThemeEditor` | `actionPerformed` | 304 | persists theme |
| `apps/wf/WFPanel` | `actionPerformed` | 374 | 2 saves (workflow node) |
| `apps/AChat` | `actionPerformed` | 151 | 2 saves (chat message) |
| `apps/Attachment` | `actionPerformed` | 355 | 2 saves (attachment) |
| `apps/wf/WFContentPanel` | `actionPerformed` | 487 | 1 save |

**(b) Raw SQL living in the client at all — 170 statements in 70 files.** These bypass the model layer and must
become repository queries in `ADempiere.Client.Core` (all of them can use the ported `Query`/`MLookup`/`MQuery`):

| Rank | File | SQL statements | Notes |
| --- | --- | --- | --- |
| 1 | `apps/search/InfoProduct` | 11 | product/price/warehouse SQL — move to `InfoProductRepository` |
| 2 | `grid/ed/VLookup` | 7 | lookup validation/auto-complete queries — use ported `MLookup` |
| 3 | `print/Viewer` | 6 | print data loading — use `PrintData`/`ReportEngine` |
| 4 | `eevolution/form/VInOutInvoiceGen` | 6 | invoice generation candidates |
| 5 | `apps/form/CreateFromShipment` | 5 | create-from source rows |
| 6 | `apps/search/InvoiceHistory` | 5 | history query |
| 7 | `apps/form/PaySelect` | 5 | payment selection |
| 8 | `apps/form/CreateFromInvoice` | 5 | create-from source rows |
| 9 | `install/Translation` | 5 | dictionary translation |
| 10 | `apps/form/Charge`, `VSetup`, `eevolution/grid/Browser` | 4 each | — |
| … | remaining 60 files | 1–4 each | see CSV `SqlStatements` column |

**Extraction rule applied throughout this plan:** a repository/service method replaces every SQL statement; a
`RelayCommand` (async) replaces the listener; the model mutation happens in the service, not the VM. Result:
**zero SQL in `*.xaml.cs` or ViewModels.**

**(c) Threading.** 13 `SwingWorker`s and 5 `Timer`s carry long-running work (queries, process execution, lookups,
heartbeat). They become `async` methods with `CancellationToken`; the ported `ASyncProcess`/`ProcessInfo` API
already exists for asynchronous process runs.

**(d) Screenshot / printing hacks to drop.** `PrintScreenPainter` (135 L, AWT `Robot`), `ScreenShot` (145 L),
`AGlassPane` (268 L, Swing glass-pane busy indicator), `Waiting` (215 L) — all replaced by WPF busy overlays and
the in-house PDF writer.

### 1.4 Business logic that must be removed from UI (beyond SQL)

| Concern | Where it lives today | Where it must go |
| --- | --- | --- |
| Zoom / jump to window (`AEnv.zoom`, `AZoomAcross`) | static UI helper | `INavigationService.ZoomAsync(tableId, recordId, query)` |
| DocAction execution + validation | `VDocAction`, `APanel` action map | `IDocumentActionService` + `DocActionViewModel` |
| Process invocation + parameter dialog | `ProcessCtl` (674 L), `ProcessModalDialog`, `ProcessPanel` | `IProcessRunner` (`ProcessInfo` already ported) |
| Grid navigation/commit (`GridController`, 1,583 L) | UI class holding `GridTab` state | `GridTabViewModel` (wraps ported `GridTab`) |
| Record access / role checks (`RecordAccessDialog`) | dialog | `IAccessService` (ported `MRole` logic) |
| Field display logic (`GridField.isDisplayed`, `AD_Val_Rule`) | already in `GridField` | unchanged — already ported |
| Context / session (`Env`, `AEnv`) | static `Env` + `AEnv` | `IEnvContext` singleton (wraps ported `Env`) |
| Window opening cache (`AEnv.getMWindowVO`) | static cache | `IWindowRepository` with `IMemoryCache` |
| Lookup caching (`VLookup` internals) | editor | ported `MLookup` + `LookupCache` service |
| Workflow activity inbox (`WFPanel`, `WFActivity`) | Swing panels | workflow VMs calling ported `MWFActivity` |

### 1.5 Dispose / rewrite triage

| Category | Files | Decision |
| --- | --- | --- |
| `org.compiere.plaf` (64) + `org.adempiere.plaf` (13) | 77 | **Do not port.** WPF-UI Fluent theme + one `Colors.xaml` resource dictionary. Preserve only the *options* (theme name, colour scheme) as settings. |
| `ALoginRes_*` (30 locale classes) | 30 | **Do not port.** Localised strings go to `Resources/Lang/*.xaml` (one dictionary per language) or `.resx`. |
| `*BeanInfo` (2) | 2 | **Do not port.** JavaBeans IDE metadata, meaningless in WPF. |
| `org.compiere.swing` custom widgets (33) | 33 | **Restyle, don't port.** Create ~15 XAML control templates + a few attached behaviours (`CButton`, `CTextField`, `CComboBox`, `CCheckBox`, `CTable`→`DataGrid`, `CPanel`, `CTabbedPane`, `CDialog`, `CScrollPane`, `CColumnControlButton`→`DataGrid` column chooser, `CollapsiblePanel`, `ColorEditor`). |
| `org.compiere.grid.ed` (59) | 59 | **Rewrite as WPF editors** (see table 2.3). The 1:1 behaviour (lookup, calculator, calendar, number formatting) must be preserved; the drawing code is thrown away. |
| Everything else | 226 | **Rewrite/port** into `ADempiere.Client.Core` (VM/service) + `ADempiere.Client.Wpf` (XAML). |

---

## 2. Component-by-Component Migration Table

Legend — **WPF artifact:** `V` = `.xaml` view, `VM` = ViewModel (`ADempiere.Client.Core`), `S` = Service/Repository,
`Ctrl` = reusable WPF control, `Th` = theme/resource, **D** = discard. **CX:** L/M/H.

### 2.1 Shell, session, window management (`org.compiere.apps` core)

| Java class | Lines | WPF artifact | CX | Depends on |
| --- | --- | --- | --- | --- |
| `AStart` | 153 | `App.xaml.cs` + `ShellWindow` (V) | L | DI host, theme |
| `AEnv` | 1,210 | `ShellViewModel` (VM) + `IWindowManagerService` (S) | **H** | ported `Env`, `GridWindowVO`, `MTree`, menus |
| `ALogin` + `ALoginRes` | 967 + 30×~76 | `LoginWindow` (V) + `LoginViewModel` (VM) — **D** the 30 resource classes | M | `MSession`, `MUser`, `MRole` (ported) |
| `WindowManager` | 203 | `WindowManagerService` (S) | L | shell VM |
| `AMenu` / `AMenuStartItem` / `AMenu` tree | 786 / 371 | `MenuViewModel` + `INavigationService` (VM/S) | **H** | ported `MTree`/`MMenu`, favourites |
| `AWindow` / `AWindowListener` | 234 / 68 | `WindowHostViewModel` (VM) | M | `GridWindow` |
| `APanel` | 2,920 | `DynamicWindowView` (V) + `WindowViewModel` (VM) + `ActionDispatcherService` (S) | **H** | `GridWindow/GridTab/GridField`, toolbar, DocAction |
| `ATask` | 132 | `TaskPaneViewModel` (VM) | L | navigation |
| `AMenu` start item launching | — | `ProcessLauncherService` (S) | M | `ProcessInfo` |
| `ADialog` | 449 | `IDialogService` (S) + `ContentDialog` usage | M | — |
| `ADialogDialog` | 343 | merged into `IDialogService` | L | — |
| `ConfirmPanel` | 740 | `DialogFooter` control (Ctrl) + `ConfirmPanelViewModel` | M | — |
| `ProcessCtl` | 674 | `ProcessRunnerService` (S) — **new**, mirrors `ProcessCtl` on ported `ProcessInfo` | **H** | `ProcessInfo`, `MPInstance` |
| `ProcessController` / `ProcessDialog` / `ProcessModalDialog` | 841 / 192 / 276 | `ProcessParametersViewModel` + `ProcessDialogView` (VM/V) | H | `MPInstancePara`, `MProcess` |
| `ProcessPanel` | 772 | `ProcessPanelView` (V) + VM | M | process runner |
| `StatusBar` / `IStatusBar` | 272 / 16 | `StatusBarView` (V) + `StatusService` (S) | L | — |
| `WindowMenu` | 424 | `MainMenuViewModel` (VM) — `Menu` in `ShellWindow` | M | navigation |
| `TabSwitcher` | 124 | `Ctrl+Tab` behaviour / `TabControl` | L | — |
| `AppsAction` / `AProcessAction` | 316 / 128 | `ICommand`-based `ActionCatalog` (S) + key bindings | M | — |
| `ADialog`, `ARequest`, `ASearch`, `AboutBox`, `Attachment` (654) | — | `AboutWindow` (V), `RequestView` (V), `SearchViewModel`, `AttachmentsView` (V) + `AttachmentService` (S) | M | `MAttachment` |
| `EMailDialog` (482), `Preference` (735), `Help`/`OnlineHelp` (200/361), `RecordInfo`/`FieldRecordInfo` | — | `EmailComposerView` (V), `PreferenceView` (V), `HelpView` (WebView2), `RecordInfoView` (V) | M | `Ini`, `MUserMail` |
| `AExport`, `AZoomAcross`, `DeleteSelection`, `AArchive`, `AApplet` | 106–193 | `ExportService` (S), `ZoomAcrossService` (S), `DeleteCommand`, `ArchiveService (S)` | L–M | — |
| `Waiting` / `AGlassPane` / `SwingWorker` / `PrintScreenPainter` / `ScreenShot` | 215/268/221/135/145 | **D** — replaced by `BusyOverlay` (Ctrl), `async/await`, and the PDF writer | — | — |
| `ALayout`/`ALayoutCollection`/`ALayoutConstraint`/`AFocusTraversalPolicy`/`AKeyboardFocusManager`/`AStatusBar`-helpers | — | **D** — WPF layout engine replaces them | — | — |

### 2.2 Dynamic window renderer (the metadata-driven core)

| Java class | Lines | WPF artifact | CX | Depends on |
| --- | --- | --- | --- | --- |
| `APanel` | 2,920 | `DynamicWindowView` (V) + `WindowViewModel` (VM) — one VM per open window | **H** | `GridWindow`, toolbar service, DocAction |
| `GridController` | 1,583 | `GridTabViewModel` (VM) — wraps ported `GridTab`; row navigation, commit, `TableModel` events → `ObservableCollection` | **H** | `GridTab`, `GridField`, `GridTable` |
| `VPanel` | 738 | `TabContentView` (V) — single-row form layout generated from `GridTab` fields | **H** | dynamic `DataTemplate` per display type |
| `VTabbedPane` | 366 | `TabControl` + `TabHostViewModel` | M | — |
| `VTable` / `VTableExcelAdapter` | 209 / 214 | `DataGrid` with generated `DataGridTemplateColumn` (see [WPF_DATAGRID_SPEC.md](WPF_DATAGRID_SPEC.md)); Excel adapter → `ExportService` | M | `GridTable` |
| `VSortTab` / `SortTabController` | 572 / 365 | `SortTabView` (V) + VM (multi-select ordering) | M | — |
| `VOnlyCurrentDays` | 170 | `CurrentDaysFilter` control (Ctrl) | L | — |
| `APanelTab` | 53 | `ITabHost` interface (C#) | L | — |
| `GridSynchronizer` | 79 | parent/child row sync in `GridTabViewModel` | M | — |
| `RecordAccessDialog` | 357 | `RecordAccessDialog` (V) + `IAccessService` (S) | M | `MRole` |
| `VCreateFromDialog`/`VCreateFromFactory`/`CreateFrom`/`ICreateFrom` | 215/90/259/29 | `CreateFromDialogView` (V) + `ICreateFromViewModel` | M | MiniGrid |
| `VDocAction` | 426 | `DocActionViewModel` + `DocActionBar` (V) | M | `DocAction` (ported) |
| `VPayment` | 947 | `PaymentAllocationView` (V) + VM (used by PaymentForm, Allocation) | **H** | `MPayment`, `MAllocationHdr` |
| `VAlert`, `RecordInfoController`, `XLookup` | 113/432/168 | `AlertBadge` (Ctrl), `RecordInfoViewModel`, `XLookupService` | L–M | — |
| `FieldAutoCompleter`, `VLookupAutoCompleter`, `AutoCompleter`/`AutoCompletion`/`ADempiereAutoCompleteDecorator`, `CityAutoCompleter` | 568/289/290/284/221/242 | one `AutoCompleteService` + `AutoCompleteTextBox` control (Ctrl) | M | ported `MLookup` |

### 2.3 Cell editors (`org.compiere.grid.ed`, 59 files) — one row per editor family

| Java class(es) | Lines | WPF artifact | CX |
| --- | --- | --- | --- |
| `VLookup` | 1,967 | `LookupEditor` (Ctrl) + `LookupViewModel` (async search, validation, auto-complete) | **H** |
| `VNumber` / `MNumber`-formatters | 888 | `NumberEditor` (Ctrl) + `NumberFormatService` | M |
| `VDate` / `Calendar` / `MDocDate` | 693 / 903 / 303 | `DateEditor` (Ctrl) + WPF `Calendar` popup | M |
| `VString` / `VText` / `VTextLong` / `VMemo` / `VPassword` / `VLine` / `VOvrCaret` | 388/253/282/292/219/144/112 | `TextEditor`, `MultiLineEditor`, `PasswordEditor` (Ctrl) | L–M |
| `VCheckBox` / `VRadioButton` | 306 / 300 | `bool` editors (`CheckBox`, `RadioGroup`) | L |
| `VComboBox` / `ComboSelectionManager` | 229 / 63 | `ComboEditor` (Ctrl) binding `ValueNamePair` | L |
| `VLocation` / `VLocationDialog` | 464 / 770 | `LocationEditor` + `LocationDialog` (V) | M |
| `VLocator` / `VLocatorDialog` | 649 / 493 | `LocatorEditor` + dialog | M |
| `VAccount` / `VAccountDialog` | 503 / 1,202 | `AccountEditor` + account tree dialog | **H** |
| `VPAttribute` / `VPAttributeDialog` | 669 / 894 | `AttributeEditor` + dialog (attribute set instance, lot/serial) | **H** |
| `VAssignment` / `VAssignmentDialog` | 447 / 381 | `ResourceAssignmentEditor` + dialog | M |
| `VBinary` / `VImage` / `VImageDialog` / `VFile` / `VURL` | 344/260/255/457/516 | `FileEditor` (binary/image/url) + preview | M |
| `VChart` | 187 | `ChartView` (LiveCharts2/OxyPlot) | M |
| `VColor` | 355 | `ColorEditor` (colour picker) | L |
| `VHeaderRenderer` / `VCellRenderer` / `VCellEditor` / `VEditor`/`VEditorFactory`/`VManagedEditor`/`VRowIDEditor`/`VRowIDRenderer`/`Editor`/`HTMLEditor`/`ValuePreference`/`Calculator` | ~3,500 total | `EditorFactoryService` (S) mapping `DisplayType` → `DataTemplate`; `MiniTable`-cell equivalents; calculator as `CalculatorViewModel` | M |

**Design note:** in WPF this becomes **one** `EditorFactoryService` returning a `DataTemplate` per
`DisplayType`/`AD_Reference_ID` (plus `AD_Val_Rule` and `AD_Field` overrides) — not 59 controls. The 59 Java
classes collapse to ≈ 18 controls + 1 factory.

### 2.4 Grids and mini-grids

| Java class | Lines | WPF artifact | CX | Notes |
| --- | --- | --- | --- | --- |
| `minigrid.MiniTable` | 2,066 | `MiniGrid` (Ctrl) — read-only configuration of the same `DataGrid`, typed columns, multi-select, check column, key column (see [WPF_DATAGRID_SPEC.md](WPF_DATAGRID_SPEC.md) §7) | **H** | used by every dialog/search; build once |
| `minigrid.MiniCellEditor` / `IDColumnEditor` / `ROCellEditor` / `CheckRenderer` / `IDColumnRenderer` / `ButtonRenderer` | 142/137/54/117/126/116 | `MiniGrid` column templates | L–M | folded into `MiniGrid` |
| `VTable` | 209 | `DataGrid` (dynamic columns) | M | |

### 2.5 Search / Info windows (`org.compiere.apps.search`, 25 files)

Strategy: **one** `InfoViewModel` base + `InfoView` (generic) driven by `Info_Column` definitions + one
`InfoRepository` per entity; subclasses only override the query and column set — exactly like Java but with the
SQL moved out.

| Java class | Lines | WPF artifact | CX |
| --- | --- | --- | --- |
| `Info` (abstract) | 2,034 | `InfoViewModel` (VM) + `InfoView` (V) + `IInfoRepository` (S) | **H** |
| `Find` | 2,084 | `FindViewModel` + `FindView` (advanced query builder over ported `MQuery`) | **H** |
| `InfoProduct` | 1,973 | `InfoProductViewModel`/`Repository` (11 SQL → repo) | **H** |
| `InvoiceHistory` | 919 | `InvoiceHistoryViewModel` | M |
| `InfoBPartner` | 726 | `InfoBPartnerViewModel` | M |
| `InfoPAttribute` / `PAttributeInstance` | 684 / 453 | `AttributeInfoViewModel` | M |
| `InfoInvoice` / `InfoCashLine` / `InfoOrder` / `InfoPayment` / `InfoInOut` / `InfoGeneral` / `InfoAsset` / `InfoAssignment` | 683/644/571/557/457/523/418/352 | `Info*ViewModel` subclasses (thin) | L–M each |
| `InfoSchedule` / `VSchedule` / `VSchedulePanel` / `VScheduleTimePanel` | 451/180/426/310 | `ScheduleViewModel` + Gantt view (custom control) | **H** |
| `Info_Column` / `InfoFactory` / `FindValueRenderer` / `FindValueEditor` / `FindCellEditor` | 111/45/247/173/164 | `InfoColumnDefinition` model + templates | L–M |

### 2.6 Hardcoded forms (57 files) — grouped

| Group | Java classes | Total lines | WPF artifact | CX |
| --- | --- | --- | --- | --- |
| **Payment/allocation** | `Allocation` (1041), `VAllocation` (541), `PaySelect`(520)/`VPaySelect`(629), `PayPrint`(234)/`VPayPrint`(536), `PaymentFormController` (1086) | ~4,600 | `PaymentAllocationView/VM`, `PaymentSelectionView/VM`, `PaymentPrintView/VM` | **H** |
| **Matching** | `Match` (517)/`VMatch` (511), `VFactReconcile` (684) | ~1,700 | `BankMatchView/VM`, `FactReconcileView/VM` | **H** |
| **Bank statement** | `BankStatementMatchController` (1,068), `VBankStatementMatch` (612) | ~1,700 | `BankStatementMatchView/VM` | **H** |
| **Create-from dialogs** | `CreateFromShipment` (834)/`VCreateFromShipmentUI` (570), `CreateFromInvoice` (679)/`VCreateFromInvoiceUI` (414), `CreateFromStatement` (363)/`VCreateFromStatementUI` (349), `CreateFromRMA` (215)/`VCreateFromRMAUI` (214), `CreateFromHelper` (100), `CreateFrom` (259) | ~4,000 | one `CreateFromDialogView` + per-source VMs (already grouped in C#) | **H** |
| **BOM** | `BOMDropController` (1,310), `VBOMDrop` (685), `VTreeBOM` (922), `BOMDropForm` (181) | ~3,100 | `BomDropView/VM`, `BomTreeView` | **H** |
| **Warehouse browser** | `eevolution/grid/Browser` (1,746), `VBrowser` (836), `VBrowserTable` (767), `VBrowserSearch` (214) | ~3,500 | `WarehouseBrowserView/VM` (+ `MiniGrid`) | **H** |
| **Invoice generation** | `InvoiceGen` (312)/`VInvoiceGen` (218), `InOutGen` (339)/`VInOutGen` (230), `eevolution VInOutInvoiceGen` (829), `InvoiceGenFromShipment` (296)/`VInvoiceGenFromShipment` (229), `TrxMaterial`(206)/`VTrxMaterial`(301), `Stocktake`(150)/`VStocktake`(289) | ~3,400 | separate small VMs/views (list + parameters + generate) | M |
| **Setup/admin** | `VSetup` (508), `DeleteEntityControler`(319)/`VDeleteEntity`(335), `TreeMaintenance`(217)/`VTreeMaintenance`(327), `VAttributeGrid`(549), `VFileImport`(429)/`FileImportController`(370), `VGenPanel`(385), `Archive`(219)/`ArchiveViewer`(461), `Merge`(298)/`VMerge`(245), `Charge`(403)/`VCharge`(258) | ~5,000 | one view/VM each | M |
| **Framework** | `FormFrame` (688), `FormPanel` (55), `GenForm` (128), `ICreateFrom` (53), `SmallViewController`(997)/`SmallViewEditable`(79), `SortTabController`(365), `DeleteSelectionController`(221), `RecordInfoController`(432), `CAbstractEditorController`(421)/`CEditorController`(86)/`CPaymentEditor`(71) | ~3,500 | `FormHostViewModel` + `FormHostView` (hosts any form as a tab), plus the controller VMs **ported nearly verbatim** (they are Swing-free) | M |

**Shortcut:** the 4,500 lines in `org.adempiere.controller*` and ~7,000 lines of `apps/form` business classes are
**Swing-free** and can be ported mechanically as ViewModels (they already implement MVC). Only their `V*` views
need XAML.

### 2.7 Report / print / charts / workflow / setup

| Java class | Lines | WPF artifact | CX |
| --- | --- | --- | --- |
| `print/Viewer` | 1,624 | `ReportViewerView` (V) + `ReportViewModel` — render with the **already-ported** `ReportEngine`/`PrintData` + in-house PDF writer (`Compiere.Print.Pdf.PdfRender`) | **H** |
| `print/*` (other 5: `AWriter`, `ExportDialog…`) | — | `ReportExportService` (S) (PDF/PS/XLSX writers already exist in `ADempiere.Core`) | M |
| `report/core/*` (8) | — | `ReportViewModel` + `ReportRunnerService` (port existing classes) | M |
| `apps/graph/*` (8) | — | `ChartView` + LiveCharts2/OxyPlot (replace JFreeChart) | M |
| `jr/report/*` (3) | — | **Replace** Jasper integration with the ported PDF pipeline; no Jasper dependency | M |
| `apps/wf/*` (7: `WFPanel` 772+824, `WFContentPanel`, `WFNode*`, `WFActivity`) | ~3,000 | `WorkflowInboxView/VM`, `WorkflowNodeView/VM` (ported `MWFActivity`/`MWFNode`) | **H** |
| `install/*` (5) | — | `SetupWizardView` (WPF-UI wizard) | M |
| `util/*`, `spi`-ish helpers | — | `PlatformServices` (S): browser launch, file dialogs, screenshots (optional) | L |

### 2.8 Family rules for the remaining files

1. **`V*` class in any package** → a `View` (XAML) + `ViewModel`, with `*Controller`/`*Model` (Swing-free) ported
   as the VM base. The `V*` painting code is discarded, the layout is re-authored with WPF panels.
2. **`M*`/`Info*` business class** → `ViewModel` (UI state) + `Repository/Service` (the SQL).
3. **`C*` widget (`org.compiere.swing`)** → a control style/template in `Resources/Controls/*.xaml`; no per-widget
   class unless it has behaviour (`CColumnControlButton` → column-chooser behaviour; `CollapsiblePanel` → control).
4. **`ALoginRes_*`, `*BeanInfo`, `org.compiere.plaf/**`, `org.adempiere.plaf/**`** → **discard**.
5. **Anything with `SwingWorker`/`Timer`/`Runnable`** → `async` + `CancellationToken` in the service.

---

## 3. Phased Execution Order

Phases are dependency-ordered; each has an exit criterion that is testable without the next phase. Estimates are
for a developer familiar with WPF and ADempiere (calendar days of focused work).

### Phase 0 — Foundations (5 d)
- Create `ADempiere.Client.Core` (net8.0, no WPF) and `ADempiere.Client.Wpf` (net8.0-windows) projects; add to solution;
  keep `dotnet build -warnaserror` green.
- Add packages: **WPF-UI** (MIT), **CommunityToolkit.Mvvm** (MIT), **Microsoft.Extensions.Hosting/DI/Logging** (MIT),
  **Microsoft.Xaml.Behaviors.Wpf** (MIT). Charts package chosen in Phase 8.
- `App.xaml.cs`: generic host, DI registration, global exception handler → error dialog + log, theme bootstrap.
- Discard list executed (plaf/locales/BeanInfo not added at all).
- **Exit:** app starts to an empty shell window; DI resolves a dummy VM; build + existing 150 checks still green.

### Phase 1 — Shell: login, session, menu, window manager (12 d) — contract in [WPF_SHELL_SPEC.md](WPF_SHELL_SPEC.md)
- `IEnvContext`/`EnvContext` (wraps ported `Env`, `MSession`), `IStatusService`, `IDialogService`,
  `INavigationService`, `IWindowManagerService`.
- `LoginWindow`/`LoginViewModel` (replaces `ALogin` + `ALoginRes`), language/role/client selection, credential validation
  through ported `MUser`/`MSession`.
- `ShellWindow` with WPF-UI `NavigationView` = `AMenu` tree (ported `MTree`/`MMenu`), status bar, tabbed document host.
- `MenuViewModel` + favourites/recent (replaces `AMenuStartItem`, `WindowMenu`).
- **Exit:** login works against a real DB; menu loads from the dictionary; windows open as empty tabs from menu.

### Phase 2 — Dynamic window renderer (20 d) ← *the core of the product*
Grid control decided: **built-in WPF `DataGrid`** — implementation contract in [WPF_DATAGRID_SPEC.md](WPF_DATAGRID_SPEC.md).
1. `WindowViewModel` + `DynamicWindowView`: tabs → label/value form (`VPanel`) or grid (`VTable`), generated from
   `GridTab`/`GridField`.
2. `GridTabViewModel` (port of `GridController`): row navigation, new/delete/save, commit, `ObservableCollection`
   projection of `GridTable`, sorting/filtering, current-row sync.
3. `EditorFactoryService` + first editors: `TextEditor`, `NumberEditor`, `DateEditor`, `CheckEditor`, `ComboEditor`
   (Phase 3 adds the rest).
4. `ActionDispatcherService` + toolbar skeleton (new/save/delete/refresh/find/print/zoom/process/DocAction).
5. **Exit:** a real window (e.g. Business Partner) opens, browses, edits, saves; a second window opens in parallel;
   no SQL in VM (review gate).

### Phase 3 — Editors and lookups (18 d)
- `LookupEditor` (replaces `VLookup` 1,967 L): async `MLookup` binding, validation, auto-complete, "record not
  found → create" flow, `AD_Val_Rule` enforcement.
- `LookupCacheService`, `AutoCompleteService` (replaces the 6 auto-complete classes).
- Remaining editors: `VLocation/VLocator/VAccount/VPAttribute/VAssignment/VBinary/VImage/VFile/VURL/VChart/VColor`
  families + their dialogs.
- `MiniGrid` control (`minigrid/MiniTable`) — used by every dialog from here on.
- **Exit:** a window with lookup fields, BPartner location, product attributes and account fields works end-to-end;
  MiniGrid renders/searches/returns selections.

### Phase 4 — Actions, processes, DocAction (10 d)
- `ProcessRunnerService` (replaces `ProcessCtl`) on ported `ProcessInfo`: parameter dialog, async run, progress
  reporting, cancellation, log viewer, `ASyncProcess` callbacks.
- `DocActionViewModel`/`DocActionBar` (replaces `VDocAction`): available actions from ported `DocAction`, confirmation
  dialogs, error surfacing.
- `ZoomAcrossService` (`AZoomAcross`), `DeleteSelection`, `AExport` (CSV/XLSX/PDF via ported writers).
- **Exit:** complete a document from the toolbar; run a process with parameters; zoom across a record.

### Phase 5 — Info / search windows (15 d)
- `InfoViewModel`/`InfoView` generic + `FindViewModel` (advanced query) over ported `MQuery`.
- Repositories for: Product, BPartner, Order, Invoice, Payment, InOut, CashLine, Asset, Assignment, General
  (the 11 SQL statements of `InfoProduct` move to `InfoProductRepository`).
- `InfoSchedule`/`VSchedulePanel` Gantt (own control).
- **Exit:** every lookup field / zoom / find uses the new Info windows; no `JOptionPane`-style blocking search.

### Phase 6 — Create-from & mini-grid dialogs (10 d)
- `CreateFromDialogView` + VMs (shipment/invoice/statement/RMA/helper) reusing `MiniGrid`.
- `VCreateFromFactory` → `ICreateFromViewModelFactory`.
- **Exit:** "Create from …" flows produce documents through the ported model layer.

### Phase 7 — Hardcoded forms, batch 1 (30 d)
- Port the Swing-free controllers first (`org.adempiere.controller*`, ~4,500 L): Allocation/Payment, SmallView,
  SortTab, RecordInfo, FileImport, DeleteSelection.
- Views: PaymentAllocation, PaymentSelection, PaymentPrint, BankMatch, FactReconcile, BankStatementMatch.
- Tree panel (`VTreePanel` → `TreePanel` control) + `TreeMaintenance`.
- **Exit:** the financial/adjustment work a finance user needs daily is available in WPF.

### Phase 8 — Forms batch 2, warehouse, reports, charts (15 d)
- BOM drop, warehouse Browser (+ search), invoice/inout generation, stocktake, trx material, merge, charge, archive.
- `ReportViewerView` over ported `ReportEngine`+PDF writer, export service (PDF/PS/XLSX already ported).
- Charts with LiveCharts2/OxyPlot; replace `jr/report` with the PDF pipeline.
- **Exit:** reporting and warehouse flows functional; no Jasper dependency remains.

### Phase 9 — Workflow, setup, polish (12 d)
- Workflow inbox (`WFPanel`/`WFActivity`), activity zoom, attachments/chat (`AChat`, `Attachment`).
- Setup wizard (`org.compiere.install`), preferences, help (WebView2).
- UX polish (Section 4), accessibility, keyboard shortcut map, dark mode, high-DPI, performance pass.
- **Exit:** feature parity checklist signed off; UI automation smoke tests green.

**Phases 0–9 map 1:1 onto the `Phase` column of `docs/wpf-client-migration-matrix.csv`** (79/108/13/63/22/25/9/70/29/12 files respectively).
Phase 4 gathers the action/process infrastructure that the classifier initially filed under Phase 1/2.

**Total ≈ 147 developer-days** (≈ 30 weeks single developer, ≈ 12–14 weeks with 2–3 developers). Phase 2 is the
critical path and should start first even if Phase 1 slips.

---

## 4. Modern WPF UX Improvements

### 4.1 Shell & navigation
- **WPF-UI `NavigationView`** instead of the Java `AMenu` tree + MDI (shell/tab contract in [WPF_SHELL_SPEC.md](WPF_SHELL_SPEC.md)): collapsible side navigation with icons,
  search box, favourites and recent items; windows open as tabs in a `TabControl` document host (not separate
  `JFrame`s), with tab tearing optional.
- **Command palette (Ctrl+K)** searching menus, windows, processes, saved queries and recent records — one entry
  point instead of navigating the tree (this is the single biggest usability win over Swing).
- **Breadcrumbs + tabs**: `Client / Sales / Order / 1002345`, tabs reorderable, middle-click close, "close all others".
- **Keep-alive document tabs** with lazy reload and dirty-state guard (replaces `WindowManager` hidden-window hacks).

### 4.2 Dynamic windows
- **Async DataGrid with live filtering**: every grid bound to `ICollectionView` (in-memory filtering for loaded
  pages); server-side filter via ported `MQuery` after debounce; multi-column sort; per-user column order/width and
  saved layouts (replaces `CColumnControlButton`).
- **Non-blocking loading**: skeleton rows / WPF-UI `ProgressRing` overlay + `IsBusy` binding instead of `AGlassPane`
  and `Waiting`; long queries get a cancellable "still running" affordance.
- **Inline validation** with `INotifyDataErrorInfo` (red border + tooltip) driven by `AD_Val_Rule`/mandatory flags —
  no modal dialogs for field errors.
- **Forms**: two-column label/value layout with auto-collapsing empty optional fields ("show all fields" toggle),
  replacing the dense `VPanel` grid; sticky tab header with record summary.
- **Record navigation**: first/prev/next/last plus "jump to record", and a record-history flyout (ported
  `MChangeLog` data) — Swing has none.
- **Undo/redo of unsaved cell edits** (`Ctrl+Z`) via an edit journal in `GridTabViewModel`.

### 4.3 Lookups & pickers
- **Type-ahead lookup** with debounced async search, paging in the dropdown, "show more", and a "create new" row at
  the bottom; keyboard-first (`F4`/`Alt+↓`), `Enter` accepts, `Esc` reverts.
- **Info windows become dockable side panels** for lookup flows instead of modal `JDialog`s, so the user can keep
  the form visible while picking.
- **Contextual recent values** per field and per user.

### 4.4 Dialogs & feedback
- **WPF-UI `ContentDialog`** for confirmations instead of `JOptionPane`; **toast notifications** for success/info
  instead of modal boxes; **error panel** with copy-to-clipboard of exception details + log correlation id.
- **Process parameters** in a two-pane dialog (parameters left, preview/log right), with a progress bar, elapsed
  time, cancel button and "run in background" (replaces `ProcessModalDialog`/`Waiting`).
- **DocAction** as a split button with the default action + dropdown of available actions, each with its
  preconditions surfaced (tooltip) rather than failing after the click.

### 4.5 Lists, trees, grids
- **`DataGrid` virtualization** (`Recycling`, pixel scroll — see [WPF_DATAGRID_SPEC.md](WPF_DATAGRID_SPEC.md)) with row grouping (Java `MiniTable` has none), frozen
  identifier columns, sticky header, row details pane.
- **Tree panel** (`VTreePanel` → `TreeView`): lazy children, search box that filters/highlights, drag-and-drop
  (`VTreeTransferHandler` → WPF drag-drop with the same payload rules).
- **Density setting** (compact/comfortable) and **zebra striping** as user preferences.

### 4.6 Reports & export
- **ReportViewer** with continuous scroll, zoom, text search, thumbnails, print via the in-house PDF writer, and
  "email as PDF" in one click — no external PDF viewer window.
- **Export any grid** to XLSX/CSV/PDF from the toolbar (writers already ported), with the current filter/sort honourhood.

### 4.7 Platform-level
- **Dark/light theme** (WPF-UI) with system-theme following; the Java PLAF editor (`CompiereThemeEditor`,
  `PLAFEditor`, 1,200+ lines) disappears.
- **High-DPI and per-monitor scaling** (WPF native; Swing needed hacks).
- **Accessibility**: automation peers, `TabIndex` order derived from `AD_Field` sequence, screen-reader names from
  `AD_Field`/`AD_Element` translation, keyboard shortcuts for every toolbar action and documented in a shortcut
  cheatsheet (F1).
- **Localization**: WPF resource dictionaries per language (replaces 30 `ALoginRes_*` classes), live language
  switch without restart.
- **Resilience**: async commands with `CancellationToken`, retry/backoff on transient DB errors, offline indicator,
  and a diagnostics pane (log tail) instead of `CLogMgt` console output.

---

## 5. Risks, decisions and open questions

1. **Grid control — DECIDED: built-in WPF `DataGrid`.** No commercial grid. The implementation contract
   (dynamic column generation from `GridTab`/`GridField`, per-`DisplayType` cell/editor templates, `Recycling`
   virtualization, one-time width measurement, paging/row budget, edit lifecycle, per-user layout persistence, and the
   `DataGrid` pitfall mitigations) is specified in [WPF_DATAGRID_SPEC.md](WPF_DATAGRID_SPEC.md).
2. **Charts**: LiveCharts2 (MIT, modern) vs OxyPlot (MIT, mature). Needed by Phase 8 only.
3. **Window containment — DECIDED: tabs inside one shell window** (tabbed MDI), not floating `Window`s per record.
   The contract (shell layout, `DocumentViewModel`, keep-alive `DocumentHost`, `IWindowManagerService`, LRU eviction,
   dialogs-vs-progress-tabs, session restore, shortcut map, phase-1 acceptance criteria) is specified in
   [WPF_SHELL_SPEC.md](WPF_SHELL_SPEC.md).
4. **Lookup performance**: 1,967-line `VLookup` in Java has ad-hoc caching; the ported `MLookup` cache must be
   verified against the client's expectations (validation-only lookups vs searchable lookups).
5. **170 SQL statements**: each needs a repository method and a review that no access control (`MRole`) is bypassed
   by moving SQL out of `Query`. This is a security-relevant refactor, not just plumbing.
6. **Workflow and Jasper**: `apps/wf` and `jr/report` are the least-documented areas; they should be budgeted after
   Phases 2–5 prove the architecture.
7. **Tests**: the existing `ADempiere.Core.Checks` (150 checks) protects the domain layer. Add
   `ADempiere.Client.Core.Tests` (xUnit) with VM tests per phase — ViewModels must be testable without WPF (that is
   why `ADempiere.Client.Core` has no WPF reference).

### Recommended next action
Start **Phase 0 + Phase 1** now: create the two projects, wire DI/theme/login/menu, and prove one end-to-end path
(login → menu → open empty window tab) against the real database. That de-risks the shell before the dynamic
renderer work in Phase 2.
