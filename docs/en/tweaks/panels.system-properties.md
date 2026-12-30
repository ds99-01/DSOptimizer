<!-- source: docs/tweaks/panels.system-properties.md sha256: e1ced4567b6684ac0d7a2a84da58dbbd07c9bfed617d13a3c1bf8511f2dbfd7d -->

# panels.system-properties – System Properties

## Verdict for 26H2
In the program as a system panel, risk: safe. On the 26H2 Home and Pro VMs the command opens the classic System Properties window, not Settings. The tab shown in the window is an inference from the process name (`SystemPropertiesComputerName.exe`), not a reading of the tab title.

## What it changes
Nothing: `kind=panel` opens a window and doesn't write to the registry, services or files. `launch` field: `file` = `control.exe`, `arguments` = `sysdm.cpl`.
The launcher starts `C:\Windows\System32\control.exe sysdm.cpl` through CreateProcess (the file only from System32, never from the current directory or `PATH`), outside the scripts' Job Object and without waiting for the window.

Rejected variants:
- `sysdm.cpl` through ShellExecute (WinUtil): in the main measurement, no new process and no window – inconclusive, because the earlier variant `control.exe sysdm.cpl,,3` had left `SystemPropertiesAdvanced.exe` open (a single-instance window – a hypothesis, without a direct reading). The follow-up measurement in a clean state confirmed the window for `control.exe sysdm.cpl`.
- `control.exe sysdm.cpl,,3`: opens `SystemPropertiesAdvanced.exe` (the Advanced tab, judging by the process name); an unnecessary variant.
- `control.exe /name Microsoft.System`: in the signed-in user's session only a new `explorer.exe /factory` without a window appears – rejected.

## Sources
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelSystem = "System Properties", `InvokeScript`: `sysdm.cpl`. A hint for the list and the command, not evidence of the effect – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items – MS "Executing Control Panel Items": the example `control.exe sysdm.cpl,,3` (tabs; the numbering changed between versions).
- Reading from 26H2 VMs (build 26300.9457), Home and Pro, 2026-10-19 (CreateProcess `control.exe sysdm.cpl`, clean state): the System Properties window (`#32770`) in the `SystemPropertiesComputerName.exe` process. Which tab it shows is an inference from the process name (default: "Computer Name"); the window title doesn't settle it, and there is no MS quote about this file.

## Defaults on a fresh 26H2
Not applicable: the item doesn't read or write any settings. The only system state after running it is the window's process (VM reading, 2026-10-19, above).

## Detection and undo
Not applicable: `kind=panel` has no detection and no undo. `Executed` only means that the process started; the program doesn't check whether the window appeared.

## Risks and warnings
- `risk=safe`: the item changes nothing in the system; you close the window yourself (DSOptimizer doesn't wait for it and doesn't close it).
- Windows shows only one of the System Properties and Performance Options windows at a time. When Performance Options is open, the program reports that the item was run, but no new window appears (watched for 15 s); after the first window is closed, the panel opens normally. The same happens without DSOptimizer. In the opposite order the second window doesn't appear either, but that was checked by starting it directly, not from the program. Measured on 2026-12-30 on Pro, English Windows, build 26300.10251.
- The window was checked on Polish and English Windows; with other regional settings the title may differ.
- It wasn't checked on a VM how this panel works when DSOptimizer runs from a different administrator account than the signed-in user's (`control.exe` and `explorer.exe` themselves use associations and COM in the elevated process; DSOptimizer controls only the path of the file it starts).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro:
- Automated test, 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. After the item was run, `SystemPropertiesComputerName.exe` was running. This proves that the process started, not that the window appeared.
- Separate measurement in the signed-in user's session, 2026-10-19 (Polish Windows): the command opened the "Właściwości systemu" (System Properties) window, the same on Home and Pro.
- Manual attempt with Win+R, 2026-10-19 (Pro): `sysdm.cpl` opens the classic window. The program uses a different command (`control.exe sysdm.cpl`), so this attempt confirms the panel, not the program's command.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session): the "System Properties" window opened (`SystemPropertiesComputerName.exe`).

The automated test confirmed that the program starts the right command, while the separate measurement and the click in the program confirmed that the window opens. Clicking this item in the program was not checked on Home or on Polish Windows.
