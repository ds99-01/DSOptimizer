<!-- source: docs/tweaks/panels.programs-features.md sha256: 5f602c6a8843e3e0d3bfd3b993cdf187b0d45222349d6a20a00d9a14b8a3bdf2 -->

# panels.programs-features – Programs and Features

## Verdict for 26H2
In the program as a system panel, risk: safe. On the 26H2 Home and Pro VMs the command opens the classic Programs and Features window, not Settings. The item only starts a program and changes nothing.

## What it changes
Nothing: `kind=panel` opens a window and doesn't write to the registry, services or files. `launch` field: `file` = `control.exe`, `arguments` = `/name Microsoft.ProgramsAndFeatures`.
The launcher starts `C:\Windows\System32\control.exe /name Microsoft.ProgramsAndFeatures` through CreateProcess (the file only from System32, never from the current directory or `PATH`), outside the scripts' Job Object and without waiting for the window.

Rejected variants:
- `appwiz.cpl` (WinUtil): the same window in the VM; the MS canonical name was chosen.

## Sources
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelPrograms = "Programs and Features", `InvokeScript`: `appwiz.cpl`. A hint for the list and the command, not evidence of the effect – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items – MS "Executing Control Panel Items": "control.exe /name Microsoft.ProgramsAndFeatures".
- https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names – MS "Canonical Names of Control Panel Items": `Microsoft.ProgramsAndFeatures` (`appwiz.cpl,-159`).
- Reading from 26H2 VMs (build 26300.9457), Home and Pro, 2026-10-19: the Programs and Features window (`CabinetWClass`) in the user's `explorer.exe` (`/factory`); it doesn't redirect to Settings.

## Defaults on a fresh 26H2
Not applicable: the item doesn't read or write any settings. The only system state after running it is the window's process (VM reading, 2026-10-19, above).

## Detection and undo
Not applicable: `kind=panel` has no detection and no undo. `Executed` only means that the process started; the program doesn't check whether the window appeared.

## Risks and warnings
- `risk=safe`: the item changes nothing in the system; you close the window yourself (DSOptimizer doesn't wait for it and doesn't close it).
- The window was checked on Polish and English Windows; with other regional settings the title may differ.
- It wasn't checked on a VM how this panel works when DSOptimizer runs from a different administrator account than the signed-in user's (`control.exe` and `explorer.exe` themselves use associations and COM in the elevated process; DSOptimizer controls only the path of the file it starts).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro:
- Automated test, 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. After the item was run, `control.exe` with `Microsoft.ProgramsAndFeatures` in the command line was running. This proves that the process started, not that the window appeared.
- Separate measurement in the signed-in user's session, 2026-10-19 (Polish Windows): the command opened the "Programy i funkcje" (Programs and Features) window, the same on Home and Pro.
- Manual attempt with Win+R, 2026-10-19 (Pro): `appwiz.cpl` opens the classic window. The program uses a different command (`control.exe /name Microsoft.ProgramsAndFeatures`), so this attempt confirms the panel, not the program's command.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session): the "Programs and Features" window opened (`explorer.exe`).

The automated test confirmed that the program starts the right command, while the separate measurement and the click in the program confirmed that the window opens. Clicking this item in the program was not checked on Home or on Polish Windows.
