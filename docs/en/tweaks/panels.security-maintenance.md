<!-- source: docs/tweaks/panels.security-maintenance.md sha256: 838beb1e7ec95f00306767d4961316797dec73c34f21d55f77521c1b65f99103 -->

# panels.security-maintenance – Security and Maintenance

## Verdict for 26H2
In the program as a system panel, risk: safe. On the 26H2 Home and Pro VMs the command opens the classic Security and Maintenance window, not Settings. The item only starts a program and changes nothing.

## What it changes
Nothing: `kind=panel` opens a window and doesn't write to the registry, services or files. `launch` field: `file` = `control.exe`, `arguments` = `wscui.cpl`.
The launcher starts `C:\Windows\System32\control.exe wscui.cpl` through CreateProcess (the file only from System32, never from the current directory or `PATH`), outside the scripts' Job Object and without waiting for the window.

Rejected variants:
- `wscui.cpl` through ShellExecute (WinUtil): the same window, but the launcher doesn't use ShellExecute. The full-path form (`control.exe "<System32>\wscui.cpl"`) wasn't measured – the catalog has the file name as the argument (measured).

## Sources
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelSecurity = "Security and Maintenance", `InvokeScript`: `wscui.cpl`. A hint for the list and the command, not evidence of the effect – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Microsoft Learn: no page with a canonical name or command for this item in Windows 11 (only WinUtil gives a name); in general, MS only confirms that Control Panel exists for compatibility and that some settings are moving to Settings: https://support.microsoft.com/en-us/windows/system-configuration-tools-in-windows-f8a49657-b038-43b8-82d3-28bea0c5666b
- https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names – MS "Canonical Names of Control Panel Items" lists only Action Center for this window (`Microsoft.ActionCenter`, "Windows 7, Windows 8, Windows 8.1"); it doesn't document a canonical name for Windows 11, so the description is based solely on the VM reading.
- Reading from 26H2 VMs (build 26300.9457), Home and Pro, 2026-10-19 (CreateProcess `control.exe wscui.cpl`): the Security and Maintenance window (`CabinetWClass`) in a new `explorer.exe /factory` of the user; `control.exe` exits with code 1 even though the window is open.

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
- Automated test, 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. After the item was run, `rundll32.exe` with `wscui.cpl` in the command line was running. This proves that the process started, not that the window appeared.
- Separate measurement in the signed-in user's session, 2026-10-19 (Polish Windows): the command opened the "Zabezpieczenia i konserwacja" (Security and Maintenance) window, the same on Home and Pro.
- Manual attempt with Win+R, 2026-10-19 (Pro): `wscui.cpl` opens the classic window. The program uses a different command (`control.exe wscui.cpl`), so this attempt confirms the panel, not the program's command.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session): the "Security and Maintenance" window opened (`explorer.exe`).

The automated test confirmed that the program starts the right command, while the separate measurement and the click in the program confirmed that the window opens. Clicking this item in the program was not checked on Home or on Polish Windows.
