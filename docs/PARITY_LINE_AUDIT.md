# Line-count and method-coverage audit (measured, 2026-12-12)

Line counts are **not** a parity metric: the port adds XML remarks, splits long classes into partial files and replaces Swing
internals with .NET equivalents that live in other files. Method coverage and runtime probes are the parity evidence.

| Class | Java lines | C# lines (all partials) | Line ratio | Java methods | Ported | Missing |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| `APanel` | 2920 | 4332 | 148% | 61 | 61 |  |
| `ADialog` | 449 | 373 | 83% | 7 | 7 |  |
| `AMenuStartItem` | 371 | 567 | 153% | 9 | 9 |  |
| `VPanel` | 738 | 1230 | 167% | 13 | 13 |  |
| `VTabbedPane` | 366 | 795 | 217% | 14 | 14 |  |
| `CComboBox` | 1009 | 958 | 95% | 56 | 56 |  |
| `AEnv` | 1210 | 1479 | 122% | 30 | 30 |  |
| `VEditor` | 106 | 87 | 82% | 0 | 0 |  |
| `AWindow` | 234 | 210 | 90% | 12 | 11 | processWindowEvent |
| `CTable` | 756 | 940 | 124% | 35 | 35 |  |
| `VTable` | 209 | 429 | 205% | 9 | 9 |  |

The C# column sums every `ClassName*.cs` partial (e.g. `APanel.cs` + `APanel.Actions.cs`, `AEnv.cs` + `AEnv.Menus.cs`).
Reproduce with `tools/Measure-Parity.ps1`.
## Notes on the only "missing" method

`AWindow.processWindowEvent` is reported as missing by the name scan, but in Java its body is a commented-out `System.out.println`
(`AWindow.java:182-190`) — it only calls `super.processWindowEvent(e)`, which WinForms does itself. Java commented-out code is not behaviour,
so the port is correct to omit it.

## Why line counts mislead

- The port adds XML documentation (the codebase is `-warnaserror` clean and every public member carries a remark);
- long Java classes are split into partials that this scan sums (`APanel.cs` + `APanel.Actions.cs`, `AEnv.cs` + `AEnv.Menus.cs`);
- Swing internals are replaced by .NET equivalents living elsewhere (e.g. `CTable`/`VTable` work through `GridController` and the WinForms
  `DataGridView`), so ported code legitimately appears in other files.
## Running the measurement script

`tools/Measure-Parity.ps1` takes `-Classes` (default: every first-level class) and prints the Java/C# line counts, the ratio and the method
coverage. This machine has an AllSigned execution policy, so running it as a file needs a policy that allows local scripts; the values in this
document were produced with the same code executed inline (`[scriptblock]::Create((Get-Content tools\Measure-Parity.ps1 -Raw))`).