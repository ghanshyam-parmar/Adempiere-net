# C# port — working context (current state)

Snapshot for resuming the ADempiere Java → C# WinForms port. The date-stamped history is in
[CLIENT_PORT_PLAN.md](CLIENT_PORT_PLAN.md); this file is the short version.

## Layout of the code

| project | target | what it is |
| --- | --- | --- |
| `src/ADempiere.Core` | `net8.0` | the ported model/process/print layer (no UI types) |
| `src/ADempiere.Client.WinForms` | `net8.0-windows` | the Swing UI port (`Compiere.Apps`, `Compiere.Grid`, …) |
| `src/ADempiere.Rpc` | `net8.0` | the client/server gRPC contract (`Protos/adempiere.proto`, `GrpcServices=Both`); referenced by the client and the server, never by Core |
| `src/ADempiere.Server` | `net8.0` (web) | the application server host (Kestrel + gRPC service over `ServerBean`, optional background servers) |
| `src/ADempiere.Setup` | `net8.0-windows` | the installer (`Compiere.Install`, Java `install/src`), .NET/ASP.NET retarget |
| `tests/ADempiere.Core.Checks` | console | 154 model checks (incl. the Java-literal reflection guard) |

Dependency rule (2026-12-23): **Core depends on neither the client nor the transport.** It has exactly two packages (Npgsql,
Oracle) and no WinForms/gRPC/ASP.NET reference; the client installs the remote `Server` transport through `Compiere.Adempiere.ClientBoot`
(`GetServer`/`IsAppsServerOK`), and the gRPC proxy lives in the client project (`src/ADempiere.Client.WinForms/Servers/Remote`).

Namespace mapping: `org.compiere.*` → `Compiere.*`, `org.adempiere.*` → `Adempiere.*`, `org.compiere.apps` → `Compiere.Apps`.
Supported databases: **PostgreSQL and Oracle only** (the MySQL/MariaDB dialects and installer configs were removed on
2026-12-16 at the user's request; Java supports them).

Removed on 2026-12-15: `src/ADempiere.Client.Core`, `src/ADempiere.Web`, `tests/ADempiere.Client.Checks`,
`tests/ADempiere.Client.LoginSmoke` — a framework-free ViewModel/service layer (plus its Blazor spike and headless tests) with no
counterpart in the Java `client/src` module. The client is one project again, like Java.

## The 5-step gate (run from `csharp/`)

```powershell
dotnet build ADempiere.sln -c Release --no-incremental -warnaserror      # 0 errors / 0 warnings
dotnet run --project tests/ADempiere.Core.Checks -c Release               # 154 passed
src\ADempiere.Client.WinForms\bin\Release\net8.0-windows\ADempiere.Client.WinForms.exe --selftest
src\ADempiere.Client.WinForms\bin\Release\net8.0-windows\ADempiere.Client.WinForms.exe --ui-smoke
src\ADempiere.Setup\bin\Release\net8.0-windows\ADempiere.Setup.exe --check --template src\ADempiere.Setup\AdempiereEnvTemplate.properties
```

The selftest writes `<exe>\log\clientYYYY-MM-DD_N.log`; a passing run ends with `selftest: OK` and no `crashes.log`.
The setup check writes `<setup exe>\setup-check.log`; a passing run ends with `setup-check: OK (…)` (resource bundles, the
`.NET` environment template, property round-trip, `Ini` interop, port probe, PFX keystore, the six `Config` classes).

**Installer scope (user decision, 2026-12-16):** this build needs **no Java runtime and no J2EE application server**. The
setup therefore writes `DOTNET_ROOT`/`ADEMPIERE_DOTNET_VERSION` instead of `JAVA_HOME`/`ADEMPIERE_JAVA_*`, configures the
ASP.NET (Kestrel) app folder with `ADEMPIERE_HTTP_PORT`/`ADEMPIERE_HTTPS_PORT`/`ASPNETCORE_URLS` instead of
Tomcat/Jetty/WildFly, replaces Ant with the native `Deployment` step, and creates PFX keystores (no keytool/JKS).

## Java-parity rules that keep biting

1. **Docking order.** WinForms docks in *reverse z-order*: a `Fill` child must be added **before** its `Top/Bottom/Left/Right` siblings
   (the last added control docks first). Java's `BorderLayout` is order-independent; the ported `Compiere.Swing.Layout.BorderLayout`
   avoids the problem inside converted panels, but forms that dock a `MenuStrip`/`StatusStrip` directly still must add the Fill child
   first (this hid the `AMenu` tab strip behind the menu bar until 2026-12-15).
2. **No `pack()`.** A WinForms form without `ClientSize`/`Size` opens at 300×300 and squeezes its children; every dialog sets an explicit
   client size + minimum + `StartPosition = CenterParent`.
3. **Reserved words.** PostgreSQL keywords used as dictionary column names must be quoted *lower-case* (`"limit"`, not `"Limit"`):
   `POInfo.QuoteColumnName` handles the `ReservedColumnNames` set in select/insert builders.
4. **Java literals only as data.** `typeof(...)`/`GetType(...)` never take an `"org.*"` string; the guard is `Java names are never
   reflection literals` in `Core.Checks` (moved there when `Client.Checks` was removed).
5. **Java commented-out code is not behaviour**; platform callbacks (`actionPerformed`, `window*`, `paint`) become .NET events/overrides.

## AMenu (the main window), current state

`Compiere.Apps.AMenu` is a line-by-line port of `client/src/org/compiere/apps/AMenu.java`:

- constructor order: splash → `createWindowNo` → `initSystem` (login, build/DB checks) → `startupEnvironment` → `MSession.get` →
  close listener → `WFActivity`/`WFPanel`/`VTreePanel` → `jbInit` + `createMenu` → tree-id query → title → progress text →
  location/`pack`/`setVisible`/maximized → `updateInfo` → InfoUpdater thread → splash dispose;
- tabs, in Java's order: **Performance** (`PAPanel`, when `PAPanel.get()` returns one) → **Menu** (tree) → **Workflow Activities** →
  **Workflow**; the port selects the Menu tab (documented deviation: Java's `JTabbedPane` default would show Performance);
- layout (ported `Compiere.Swing.Layout` managers, mirroring `AMenu.java`): `mainPanel` = `BorderLayout(0,2)` with `centerPane` CENTER and
  `southPanel` SOUTH plus 3 px side padding; `southPanel` = `BorderLayout(0,1)` with `infoPanel` NORTH and the full-width progress bar
  SOUTH; `infoPanel` = `GridLayout(rows=1, cols=2, hgap 4)` → one row of three equal cells (`bNotes | bRequests | memoryBar`, Java keeps
  rows=1 with `setColumns(2)`); the window menu strip is added after the Fill main panel so WinForms docks it first (top 28 px);
- windows are **separate frames** via `WindowManager` (Java `AWindow`), not tabs; a second open creates a second frame unless
  `SingleInstancePerWindow=Y` (Java `DEFAULT_SINGLE_INSTANCE_PER_WINDOW = false`);
- port-only members are grouped at the end of the class and documented (`GetTreeRootCount`, `GetDocumentCount`, `GetWindowNo`,
  progress accessors, `InitTree`, `SelectTab`, `OpenWindowTab`, and `AEnv.SetMainMenu(this)` so `Env.getWindow(0)`-style lookups resolve).

## Measured state (self-test log, 2026-12-11)

```
menu created, tree roots=19, windowState=Maximized, selectedTab=0,
  tabs=[0:Performance/1][1:Menu/1][2:Workflow Activities: 0/1][3:Workflow/1]
tab 0 [Performance]            visible controls=23, ink=82621/93200
tab 1 [Menu]                   visible controls=10, ink= 8528/93200
tab 2 [Workflow Activities: 0] visible controls=30, ink=93125/93200
tab 3 [Workflow]               visible controls=12, ink=93600/93200
tab opened for window 123 -> panel=True documents=1 error=<none>
window panel ink=89453/93200 size=1920x1025
documents after re-open=2, after single-instance re-open=2
OK
```

The ink counts come from `DrawToBitmap` off-screen renders in the selftest: a panel or tab page that paints nothing reports near-zero ink, so a
blank panel becomes a test failure instead of something a human has to notice.

## Known gaps (documented, not stubs)

- Groovy and BeanShell script engines (no bundled .NET equivalent).
- JasperReports/JFreeChart/SwingX: substituted with GDI+ implementations (charts, gauge, print preview, reports viewer) — see the
  `Client_PORT_PLAN` entries for each.
- Web host: removed with `ADempiere.Client.Core` (2026-12-15); the Java web client (`zkwebui`) is not ported.
- Model validators (updated 2026-12-23): all 8 dictionary validators + the GardenWorld client-level `MyValidator` load (Validators #9).
  `Freight` is a full port of the validator + freight engine, with reduced distribution/WMS ship models; `Libero` is a reduced port
  (MPPMRP planning-record creation and MPPOrder/MPPCostCollector paths are documented no-ops that log a warning); `FixedAsset` is a reduced
  port (the asset lifecycle MAssetAddition/MAssetDisposed/MAsset is reduced). See the 2026-12-23 entries in CLIENT_PORT_PLAN.md.

## Verification notes

There is no git repository in this workspace, so "rollback" means manual edits. The assistant cannot view images; UI claims are backed by
window dumps, `DrawToBitmap` pixel statistics, logs and the gate, not by looking at screenshots.
## Window panels (measured 2026-12-11)

`APanel` is complete against `APanel.java` (61/61 methods, no stubs). The self-test opens the Business Partner window and draws every one of
its 16 tabs off-screen: `window has 16 tabs … window blank tabs=0/16` (per-tab ink between 23,723 and 24,689 of 25,000 samples). Together with
the menu tabs, the menu-action dialogs and the window panel, the whole menu → window → tab chain is covered by numbers in the log.
## Standing rule (set 2026-12-14): strictly follow the Java code

Every change must mirror the Java source, not invent behaviour. When the port has to deviate, the deviation is (a) minimal, (b) recorded in
this file and in `CLIENT_PORT_PLAN.md` with the Java line it replaces, (c) never silent. Concretely:

1. **Structure and order** — class members, constructor sequence and method bodies follow `AMenu.java`, `APanel.java`, `Info.java`, `Find.java`
   etc. line by line. Java's commented-out code is *not* behaviour.
2. **Layout** — Java's layout managers (`BorderLayout`/`GridBagLayout`/`GridLayout`/`FlowLayout`/`BoxLayout`) are the ported
   `Compiere.Swing.Layout` managers; no manual `SetBounds`; no `TableLayoutPanel` remains in the client.
3. **Lifecycle** — build in the constructor path (`jbInit`/`init`), never in `OnShown`/`OnLoad`; a Java `System.exit` is a hard process exit.
4. **Class names from the dictionary** (`AD_Process.Classname`, `AD_Form.Classname`, validators, accounting docs) resolve through
   `Adempiere.Util.JavaClassNameMapper`; `Type.GetType(<java name>)` is forbidden by `Core.Checks`.
5. **Verification** — every claim is backed by the 4-step gate (`tools/gate.cmd`) or by a measured probe; "looks fine" is not evidence.

## Audit status of the client (2026-12-14)

Method-level parity measured for the largest classes: `APanel` 61/61, `Info` 72/72, `VLookup` 46/46, `VTreePanel` 16/16,
`AMenuStartItem` 12/12, `ProcessCtl` 9/9, `ProcessDialog` 15/15, `ProcessModalDialog` 17/17, `CTabbedPane` complete, `AWindow` 11/12 (the one
"missing" is Java's commented-out `processWindowEvent` body). The `base/src/org/compiere/print` package is 23/23.

Known **deviations** (each documented in `CLIENT_PORT_PLAN.md`): start tab = Menu tree (Java's `JTabbedPane` default would show Performance);
`AIcon.LargeIconSize = 16` (Java drew 24 px bitmaps in fixed 28×28 buttons); the port adds `--selftest`/`--ui-smoke`/`--open-window`/`--find`
diagnostics switches; unexpanded build templates (`AD_System.LastBuildInfo` containing `${…}`) are tolerated.

## Open regressions (2026-12-14, gate currently RED)

1. `AEnv.Exit` was `Application.Exit()` (asynchronous) — the caller kept running on disposed windows. It is now a faithful `System.exit`
   (`Environment.Exit` after flushing the log), which **exposed** that `AMenu.InitSystem`'s own `ALogin` cannot auto-login in the self-test
   context (the entry point restores the AutoLogin property before `new AMenu()`), so the self-test now ends at `AEnv.Exit(1)`.
2. The UI smoke's menu-tree step was removed: `C_BPartner`'s first tab has `IsHighVolume = Y`, so Java opens the modal Find dialog, which a
   headless smoke cannot answer (measured: count query 0 ms, then the dialog blocks).
## User properties (2026-12-14)

`AutoLogin=N` in `Adempiere.properties` (repository master copy and both build outputs), so a normal launch always shows the login window.
The property is stored encrypted (`Ini.SetProperty` encrypts in client mode); edit it through `Ini`/the Preference dialog rather than by hand.
Unattended runs force it temporarily.
## State as of 2026-12-15 (option A and the theme-only style rule COMPLETE)

- **Layout core ported and in use everywhere**: `Compiere.Swing.Layout` (`ILayoutManager`, `BorderLayout`, `FlowLayout`, `GridLayout`, `BoxLayout`,
  `GridBagLayout`, `MigLayout` subset) wired through `CPanel.SetLayout`/`GetPreferredSize`/`OnLayout` and `CDialog.Pack`. Every window, dialog and
  panel of the client uses it: `grep "new TableLayoutPanel"` over the client returns **0**.
- **Two non-layout primitives ported**: `Compiere.Util.PropertyChangeSupport` (with Java's "unchanged value fires nothing" rule) used by
  `VTreePanel` and `GridTab`; `VTable` runs a live `JTable`-style virtual model (`CellValueNeeded` reading the `GridTab`, no copied rows).
- **Theme-only styling**: every explicit font family/size literal, every literal `BackColor`/`ForeColor` and every coloured border in the client
  uses the PLAF theme accessors. Documented exceptions: `AdempiereTheme`/`CompiereTheme` (they define the theme), `AIcon` (glyph raster),
  `FontChooser`/`ThemeUtils` (font editor/theme parsing), `View` + report fonts (`AD_PrintFont` data), chart painting
  (`Graph`/`PerformanceIndicator`/`GraphUtil`), and the schedule/workflow painters' functional colours.
- **Verification gate** (`csharp/tools/gate.cmd`): build `-warnaserror` 0/0 → `Core.Checks` 151/151 → `--selftest` (layout/property/mig/grid/
  form contracts, `selftest: OK`) → `--ui-smoke` (`ui-smoke: OK`). Unattended runs suppress `Ini.SaveProperties` and never activate their
  windows (`AEnv.Unattended`).
- **Project set** — `ADempiere.Client.Core`, `ADempiere.Web`, `ADempiere.Client.Checks` and `ADempiere.Client.LoginSmoke` were removed
  (Java has no ViewModel/service layer and no Blazor client). Remaining projects: `ADempiere.Core`, `ADempiere.Core.Checks`,
  `ADempiere.Client.WinForms`, `ADempiere.DomainGenerator`, `ADempiere.PostgresSmoke`; the gate is 4 steps.
## Entry point (2026-12-15)

`Program.cs` was removed. The process entry point is the ported client class `Adempiere.Main` in
`src/ADempiere.Client.WinForms/Adempiere/Adempiere.cs` (Java `client/src/org/adempiere/Adempiere.java`; csproj
`<StartupObject>Adempiere.Adempiere</StartupObject>`): `BootHost` → `Splash.GetSplash()` → `Startup(true)` → `InstallLogFile()` →
`RunClient` (diagnostics switches, then the start class `AMenu` in the WinForms message loop). The port-only host boot, log sink, self-test
and UI-smoke code live beside it in `Adempiere/Adempiere.Diagnostics.cs` (partial class). Java's `startup(true)` body is complete in
`Adempiere.Startup`: `InitClientUi`, `EnsureConnection` (`CConnectionDialog`), `InstallConnection` (Npgsql provider from the `Connection`
property).
