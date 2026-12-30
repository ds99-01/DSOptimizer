<!-- source: docs/tweaks/panels.power-options.md sha256: 6281c40c7506e0203d8f667490ad8d524269c13fb893385fd406a3a1f551b437 -->

# panels.power-options – Power Options

## Verdict for 26H2
In the program as a system panel, risk: safe. On the 26H2 Home and Pro VMs the command opens the classic Power Options window, not Settings. The item only starts a program and changes nothing.

## What it changes
Nothing: `kind=panel` opens a window and doesn't write to the registry, services or files. `launch` field: `file` = `control.exe`, `arguments` = `/name Microsoft.PowerOptions`.
The launcher starts `C:\Windows\System32\control.exe /name Microsoft.PowerOptions` through CreateProcess (the file only from System32, never from the current directory or `PATH`), outside the scripts' Job Object and without waiting for the window.

Rejected variants:
- `powercfg.cpl` (WinUtil) and `control.exe powercfg.cpl` (previous version of the program): the same Power Options window in the VM; the MS canonical name was chosen.

## Sources
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelPower = "Power Panel", `InvokeScript`: `powercfg.cpl`. A hint for the list and the command, not evidence of the effect – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items – MS "Executing Control Panel Items": "control.exe /name *canonicalName*".
- https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names – MS "Canonical Names of Control Panel Items": `Microsoft.PowerOptions` (`powercpl.dll`, `{025A5937-A6BE-4686-A844-36FE4BEC8B6D}`).
- Reading from 26H2 VMs (build 26300.9457), Home and Pro, 2026-10-19: the Power Options window (`CabinetWClass`) in the user's `explorer.exe` (`/factory`); `control.exe` exits with code 1 even though the window is open.

## Defaults on a fresh 26H2
Not applicable: the item doesn't read or write any settings. The only system state after running it is the window's process (VM reading, 2026-10-19, above).

## Detection and undo
Not applicable: `kind=panel` has no detection and no undo. `Executed` only means that the process started; the program doesn't check whether the window appeared.

## Risks and warnings
- `risk=safe`: the item changes nothing in the system; you close the window yourself (DSOptimizer doesn't wait for it and doesn't close it).
- The item doesn't create or change power plans. The description in the previous version of the program promised the "Ultimate Performance" plan – this item doesn't do that.
- The window was checked on Polish and English Windows; with other regional settings the title may differ.
- It wasn't checked on a VM how this panel works when DSOptimizer runs from a different administrator account than the signed-in user's (`control.exe` and `explorer.exe` themselves use associations and COM in the elevated process; DSOptimizer controls only the path of the file it starts).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro:
- Automated test, 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. After the item was run, `control.exe` with `Microsoft.PowerOptions` in the command line was running. This proves that the process started, not that the window appeared.
- Separate measurement in the signed-in user's session, 2026-10-19 (Polish Windows): the command opened the "Opcje zasilania" (Power Options) window, the same on Home and Pro.
- Manual attempt with Win+R, 2026-10-19 (Pro): `powercfg.cpl` and `control.exe /name Microsoft.PowerOptions` open the classic window. The program uses only the second of these commands.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session): the "Power Options" window opened (`explorer.exe`).

The automated test confirmed that the program starts the right command, while the separate measurement and the click in the program confirmed that the window opens. Clicking this item in the program was not checked on Home or on Polish Windows.
