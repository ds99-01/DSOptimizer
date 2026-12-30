<!-- source: docs/tweaks/privacy.widgets-taskbar-da.md sha256: d1059eff28cab0a81a3f200b4c66280c9ca3b15e3ea48eef3caa91584b60e480 -->

# privacy.widgets-taskbar-da – Widgets button through TaskbarDa (user)

## Verdict for 26H2
Not in the program: the system blocks writing `TaskbarDa` (UCPD driver) for every one of our processes. Widgets are turned off by the `privacy.widgets` item (machine policy).

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`, `TaskbarDa`, DWord, `0` (`scope=user`). The toggle in Settings writes this value (0/1) and hides the button right away, but our write ends with `UnauthorizedAccessException`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457): write from `powershell.exe` and from a separate exe named `DSOptimizer.exe`.

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: `Explorer\Advanced\TaskbarDa` no value (button visible), Home and Pro.

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: write through .NET `RegistryKey` (like the app's API) and from a separate exe. Result: `UnauthorizedAccessException`, the UCPD driver is active. The toggle in Settings hides the button, but that is a system write that we can't repeat.
