<!-- source: docs/tweaks/panels.computer-management.md sha256: 09fd88c12704cf1338b36f0c7651c32162213ac9a3cc81836fd91f3126694b28 -->

# panels.computer-management – Computer Management

## Verdict for 26H2
In the program as a system panel, risk: safe. On the 26H2 Home and Pro VMs the command opens the classic Computer Management window, not Settings. The item only starts a program and changes nothing.

## What it changes
Nothing: `kind=panel` opens a window and doesn't write to the registry, services or files. `launch` field: `file` = `compmgmt.msc`, `arguments` = empty.
The launcher starts `C:\Windows\System32\mmc.exe "C:\Windows\System32\compmgmt.msc"` through CreateProcess (`.msc` always through `mmc.exe` from System32, without shell associations), outside the scripts' Job Object and without waiting for the window.

Rejected variants:
- `compmgmt.msc` through ShellExecute (WinUtil): the launcher doesn't use shell associations (`mscfile` in HKCR merges the writable HKCU); `.msc` starts as `System32\mmc.exe "<System32>\compmgmt.msc"` – this form was measured.

## Sources
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelComputer = "Computer Management", `InvokeScript`: `compmgmt.msc`. A hint for the list and the command, not evidence of the effect – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Microsoft Learn: no page with a canonical name or command for this item in Windows 11 (only WinUtil gives a name); in general, MS only confirms that Control Panel exists for compatibility and that some settings are moving to Settings: https://support.microsoft.com/en-us/windows/system-configuration-tools-in-windows-f8a49657-b038-43b8-82d3-28bea0c5666b
- Reading from 26H2 VMs (build 26300.9457), Home and Pro, 2026-10-19: the Computer Management window (`MMCMainFrame`) in an elevated `mmc.exe`. Measured command line: `"C:\Windows\system32\mmc.exe" "C:\Windows\System32\compmgmt.msc"`.

## Defaults on a fresh 26H2
Not applicable: the item doesn't read or write any settings. The only system state after running it is the window's process (VM reading, 2026-10-19, above).

## Detection and undo
Not applicable: `kind=panel` has no detection and no undo. `Executed` only means that the process started; the program doesn't check whether the window appeared.

## Risks and warnings
- `risk=safe`: the item changes nothing in the system; you close the window yourself (DSOptimizer doesn't wait for it and doesn't close it).
- The MMC console opens with administrator rights: actions in it (services, disks) change the system, and DSOptimizer doesn't undo them.
- The window was checked on Polish and English Windows; with other regional settings the title may differ.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro:
- Automated test, 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. After the item was run, `mmc.exe` with `compmgmt.msc` in the command line was running. This proves that the process started, not that the window appeared.
- Separate measurement in the signed-in user's session, 2026-10-19 (Polish Windows): the command opened the "Zarządzanie komputerem" (Computer Management) window, the same on Home and Pro.
- Manual attempt with Win+R, 2026-10-19 (Pro): `compmgmt.msc` opens the classic window. The program starts the same file with its full path through `mmc.exe`, so this attempt confirms the panel, not the program's exact command.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session): the "Computer Management" window opened (`mmc.exe`).

The automated test confirmed that the program starts the right command, while the separate measurement and the click in the program confirmed that the window opens. Clicking this item in the program was not checked on Home or on Polish Windows.
