<!-- source: docs/tweaks/ux.taskbar-end-task.md sha256: e65355278ce12a0734b93b5ad4db74d37c939c20fc1525790f11c495206a7470 -->

# ux.taskbar-end-task – Add "End task" to the taskbar menu

## Verdict for 26H2
In the program as a setting, risk: safe. A test on a 26H2 VM (Home and Pro) showed a real effect. MS source for the toggle: MS Learn "Advanced Windows Settings" (System > Advanced, item Taskbar – End Task); the page doesn't give the registry value name, which the VM test confirms. The item is manual: `suggested=false`.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings`, value `TaskbarEndTask`, **DWord**, set to `1`; `scope=user` (the signed-in user's hive).
- On a fresh 26H2 neither the value nor the `TaskbarDeveloperSettings` key exists (only the toggle in Settings creates it). Apply creates the key, undo deletes the value and the empty key created by apply.
- Apply doesn't restart File Explorer. The entry appears in the menu after File Explorer restarts: use the `tools.restart-explorer` action or sign in again.

## Sources
- https://learn.microsoft.com/en-us/windows/advanced-settings/ – MS Learn "Advanced Windows Settings" (2026-01-22): the toggle "Enable end task in taskbar by right click" in System > Advanced (25H2 and later; previously For developers).
- https://blogs.windows.com/windowsdeveloper/2023/09/26/new-experiences-designed-to-make-every-developer-more-productive-on-windows-11/ – Microsoft, 2023-09-26, accessed 2026-12-30: you can close an app by right-clicking it on the taskbar, without opening Task Manager.
- https://support.microsoft.com/en-us/servicing/os/windows-11/2024/07/july-25-2024-kb5040527-os-builds-22621-3958-and-22631-3958-preview – Microsoft, 2024-07-25, accessed 2026-12-30: "The End task option no longer shows a not responding dialog before it stops a task."
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457): mechanism read from the toggle in Settings and the change made through the registry API.

## Defaults on a fresh 26H2
Reading from the Home and Pro VMs, 2026-10-21: `TaskbarEndTask` **value missing** (off), the `TaskbarDeveloperSettings` key **missing** (Home and Pro identical). The toggle in Settings, switched on and back off, leaves an explicit value `0` instead of no value.

## Detection and undo
- Detection: `TaskbarEndTask` = DWORD 1 -> `Applied`; missing value or another value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (missing value = deleting the value and the `TaskbarDeveloperSettings` key, if it was created at apply); `original` = `<RemoveEntry>` is only the fallback.

## Risks and warnings
- `risk=safe`, `suggested=false`.
- Warning in the catalog: "Unsaved data in a program you close with "End task" may be lost." "End task" ends the program's process.
- The `effectAfter` = `explorerRestart` field says that the entry appears only after File Explorer restarts.
- DSOptimizer doesn't restart File Explorer by itself (the `tools.restart-explorer` item does that). The warning about data loss describes ending a process, not a measurement.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied` (confirmed by an independent reading), after undo `NotApplied`. Undo also deleted the `TaskbarDeveloperSettings` key created by apply. The Administrator account's HKCU didn't change.

## Observed effect
- **Pro** (English Windows) and **Home** (Polish Windows), 2026-12-28, build 26300.10251, change and undo made with version 4.0.9: after restarting File Explorer the entry is in the menu of the program's button, after undo and another restart it disappears.
- **Home** and **Pro**, 2026-10-21. Method: reading the menu items of a program's button on the taskbar after File Explorer restarted. Result, the same on both: with `TaskbarEndTask`=1 the menu has the "End task" entry; after undo and a File Explorer restart the entry isn't there.
