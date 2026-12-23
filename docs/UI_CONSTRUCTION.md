# UI construction convention (Java `jbInit` pattern)

The port builds every window/dialog/panel the way Swing does, because that is what keeps the layout and the runtime behaviour identical.

## The Java pattern (what we follow)

| Java | port |
| --- | --- |
| `class Foo extends CFrame/CDialog/CPanel` | `class Foo : CFrame/CDialog/CPanel` |
| constructor → field setup → `jbInit()` (throws `Exception`) | constructor → field setup → `InitComponents()` (or `JbInit()`) |
| `jbInit` builds **every** control, attaches listeners, sets layout managers | `InitComponents` creates **every** control, sets `Dock`/`TableLayoutPanel` cells, wires events |
| forms: `init()` → `jbInit()` | `FormFrame`/form classes: `Init()` → `InitComponents()` |
| `setVisible(true)`/`processWindowEvent(WINDOW_OPENED)` → focus, sizing | `OnShown` → focus/size **only** (never control creation) |
| `dispose()`/`preDispose()` | `Dispose(bool)`/`PreDispose()` |

Rules that follow from it and that reviewers should enforce:

1. **Controls are created in the constructor path**, not in `OnLoad`/`OnShown`/`Load`/`Shown` handlers. Lazy creation makes the first paint
   differ from Java and produces empty windows.
2. **Layout is declarative**: `BorderLayout` → `TableLayoutPanel`/`Dock` with the documented reverse-z-order rule, `GridBagLayout` →
   `TableLayoutPanel` (or `ALayout` when the Java grid is intricate), `BoxLayout` → `TableLayoutPanel`/`FlowLayoutPanel`. No manual
   `SetBounds` outside the ported `LayoutManager` implementations.
3. **Sizes come from Java's `pack()`**: an explicit `ClientSize` + `MinimumSize` computed from the content, never the 300×300 default.
4. **Listeners are wired where Java wires them** (`addActionListener`/`addChangeListener` → the matching .NET event, same method names).
5. **Java-commented-out code is not behaviour**: a Swing call that Java commented out is not ported (e.g. `AWindow.processWindowEvent`'s body).

## Audit of the current state (2026-12-12)

98 classes derive from `CFrame`/`CDialog`/`CPanel`/`Form` (the frames, dialogs, panels and forms). Of those:

- every frame/dialog **builds its controls in the constructor path** (`JbInit`/`InitComponents`/`Init`, or directly in the constructor for the
  small editor classes like `VNumber`/`VDate`, matching Java's `jbInit`);
- the `OnShown`/`OnLoad` overrides found in the client only **focus a control or size the window** — the Java `setVisible`/`windowOpened`
  equivalents (`ADialogDialog` focuses OK, `ALogin` continues auto-login, `AMenu` focuses the tree search field, `ProcessDialog` focuses the
  parameter panel, `Calendar`/`ADialogDialog` size themselves);
- controls that add no child controls on purpose are the paint-only ones: `AGlassPane`, `PerformanceIndicator`, `VChart`, `View` (print
  preview) — they draw with GDI+ where Java used Swing/JFreeChart.

Regression guard: `ADempiere.Client.Checks` fails when a `CFrame`/`CDialog`/`CPanel` creates controls or adds them to `Controls` inside an
`OnShown`/`OnLoad` handler (`"Forms build their UI in the constructor (Java jbInit)"`).
