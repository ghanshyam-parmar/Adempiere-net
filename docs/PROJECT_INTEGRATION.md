# Project integration (measured 2026-12-15)

## Dependency graph (from the `.csproj` `ProjectReference`s)

```
ADempiere.Core                (net8.0)            ← the ported model/process/print layer, no UI types
├── ADempiere.Client.WinForms (net8.0-windows)    ← the Swing → WinForms port (Compiere.Apps/Grid/…), the only client project
├── ADempiere.Core.Checks     (net8.0)            ← 150 model checks
├── tools/ADempiere.DomainGenerator (net8.0)      ← generates the X_* dictionary classes
└── samples/ADempiere.PostgresSmoke (net8.0)      ← connection smoke test
```

All five projects are in `ADempiere.sln`, so `dotnet build ADempiere.sln` builds every one of them (that is step 1 of the gate).

`ADempiere.Client.Core`, the Blazor `ADempiere.Web` spike built on it, and the two headless test projects (`ADempiere.Client.Checks`,
`ADempiere.Client.LoginSmoke`) were **removed on 2026-12-15**: they were a framework-free ViewModel/service layer with no counterpart in
the Java `client/src` module. The client is one project again, like Java.

## What is integrated with what

| question | answer |
| --- | --- |
| Does `ADempiere.Client.WinForms` use `ADempiere.Core`? | **Yes** — its only project reference. |
| Do the tests cover `ADempiere.Core`? | Yes — `ADempiere.Core.Checks` (150 checks). |
| Do the tests cover `ADempiere.Client.WinForms`? | **Not from a test project.** The desktop UI is covered by the executable's own `--selftest` (menu, tabs, window tabs, dialogs, process probes) and `--ui-smoke`, both run by the gate. |
| Are the tools integrated? | `tools/ADempiere.DomainGenerator` is a solution project referencing `ADempiere.Core`, so it builds with the gate. `tools/Measure-Parity.ps1` and `tools/gate.cmd` are scripts, not projects — they do not build. |

## Why the client has no separate service/ViewModel layer

The Java client is a **direct Swing application**: `AEnv`, `APanel`, `AMenu`, `AWindow`, … keep their state in the ported statics (`Env`,
`Ini`, `MRole`) exactly as in Java. The port mirrors that one-to-one — there is no ViewModel or service layer between the UI classes and
`ADempiere.Core`, so behaviour cannot fork away from Java. That is why `ADempiere.Client.Core` was removed.

## Gaps (and what is done about them)

1. **No test project references the WinForms assembly** (it is `net8.0-windows`, and the UI needs a message loop). Covered instead by the
   `--selftest` and `--ui-smoke` switches, whose output is asserted on every gate run (see `Adempiere.RunSelfTest`/`RunUiSmoke` in
   `Adempiere.Diagnostics.cs`).
2. **Gate is not one command.** Fixed: `tools/gate.cmd` runs the four steps in order and fails fast; the script form (`.cmd`) works even
   where PowerShell script execution is blocked by an AllSigned policy (which is the case on this machine — `Measure-Parity.ps1` has to be
   executed inline there).
3. **`Measure-Parity.ps1` is not build-integrated** because it is a measurement aid, not part of the build.
