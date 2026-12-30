<!-- source: docs/tweaks/panels.devices-printers.md sha256: 8e44f5a581256681195a0d09bee28f77dc7f7a5e169a3b11df36afd63cbb53f4 -->

# panels.devices-printers – Devices and Printers

## Verdict for 26H2
In the program as a system panel, risk: safe. On the 26H2 Home and Pro VMs the command opens the classic Devices and Printers window in File Explorer, not Settings. Caveat: it needs File Explorer of the same account running in the current session; without it, it refuses instead of leaving an elevated File Explorer behind.

## What it changes
Nothing: `kind=panel` opens a window and doesn't write to the registry, services or files. `launch` field: `file` = `shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}`, `arguments` = empty.
The launcher starts `%SystemRoot%\explorer.exe` through CreateProcess (a fixed path from `Environment.GetFolderPath(Windows)`, not System32) with the argument `shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}`, without ShellExecute and without waiting for the window. Before starting, it checks that `explorer.exe` of the same account is running in the current session (shell guard); otherwise `Failed` "File Explorer for this account isn't running in the current session – not starting an elevated File Explorer." and nothing starts.

Rejected variants:
- `Start-Process 'shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}'` (WinUtil, ShellExecute): in a session without the user's desktop (Administrator account) it blocks for about 108 s and returns the error "Wykonanie serwera nie powiodło się" (Server execution failed); in the signed-in user's session it returns an error after 49 ms even though the window is open – a false negative result. ShellExecute doesn't exist in the launcher.
- `control.exe /name Microsoft.DevicesAndPrinters` (MS canonical name): redirects to the Settings app (`SystemSettings.exe` + `ApplicationFrameHost.exe`), not to the classic window; the `ms-settings:` fallback was rejected.

## Sources
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelPrinter = "Printer Panel", `InvokeScript`: `Start-Process 'shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}'`. A hint for the list and the command, not evidence of the effect – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names – MS "Canonical Names of Control Panel Items": `Microsoft.DevicesAndPrinters` = `{A8A91A66-3A7D-4424-8D24-04E180695C7A}` ("Devices and Printers").
- Reading from 26H2 VMs (build 26300.9457), Home and Pro, 2026-10-19 (CreateProcess `C:\Windows\explorer.exe shell:::{A8A91A66-…}` in the signed-in user's session): the started `explorer.exe` exits with code 1 within 3 s, and the Devices and Printers window in File Explorer (`CabinetWClass`) belongs to a new `explorer.exe /factory,{75dff2b7-…} -Embedding` process of the user's account.

## Defaults on a fresh 26H2
Not applicable: the item doesn't read or write any settings. The only system state after running it is the window's process (VM reading, 2026-10-19, above).

## Detection and undo
Not applicable: `kind=panel` has no detection and no undo. `Executed` only means that the process started; the program doesn't check whether the window appeared.

## Risks and warnings
- No warnings in the catalog. Note in the catalog: "Needs File Explorer running for the signed-in account – if DSOptimizer runs under another administrator account, the item fails."
- `risk=safe`: the item changes nothing in the system; you close the window yourself (DSOptimizer doesn't wait for it and doesn't close it).
- The panel starts through `%SystemRoot%\explorer.exe` and needs a running File Explorer of the same account in the current session. Without it (for example, the app elevated with a different administrator account than the signed-in user), the item ends with an error and starts nothing: an elevated File Explorer would remain as a separate process (measured in the VM).
- The window was checked on Polish and English Windows; with other regional settings the title may differ.
- Only the account's shell counts as a running File Explorer (`explorer.exe` without `/factory`); `/factory` processes alone don't count, because they survive the death of the shell. The guard doesn't check the token of the shell it finds (a deliberate limitation).
- It wasn't checked on a VM how this panel works when DSOptimizer runs from a different administrator account than the signed-in user's (`control.exe` and `explorer.exe` themselves use associations and COM in the elevated process; DSOptimizer controls only the path of the file it starts).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro:
- Automated test `panels-devices-printers-no-shell`, 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. In a session without File Explorer of this account, the program returned the expected `Failed` and didn't start `explorer.exe` with this panel. This test isn't `Skip`, but it checks only the refusal, not the window.
- Separate measurement in the signed-in user's session, 2026-10-19 (Polish Windows): the command opened the "Urządzenia i drukarki — Eksplorator plików" (Devices and Printers — File Explorer) window, the same on Home and Pro.
- Manual attempt with Win+R, 2026-10-19 (Pro): `shell:::{A8A91A66-…}` opens the classic "Urządzenia i drukarki" (Devices and Printers) window. From Win+R the command goes through the shell, and in the program through `explorer.exe`, so this attempt confirms the panel, not the program's command.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session): the "Devices and Printers - File Explorer" window opened (`explorer.exe`).

The automated test confirmed the refusal without File Explorer, while the separate measurement and the click in the program confirmed that the window opens in the signed-in user's session. Clicking this item in the program was not checked on Home or on Polish Windows.
