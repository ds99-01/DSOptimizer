<!-- source: docs/tweaks/ux.classic-context-menu.md sha256: e0c58f2276ad44ae5376c71c666cb11b56a1450aac105218c2f0622c866133eb -->

# ux.classic-context-menu – Bring back the classic right-click menu

## Verdict for 26H2
Port: a test on a 26H2 VM (Home and Pro) showed a real effect. There is no MS documentation for these keys in our source; the evidence is the VM test (observation below). Since version 4.0.9 the item writes two keys, because the newer Windows 11 menu doesn't react to the first one alone. The item is manual: `suggested=false`.

## What it changes
- `HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32`, **default value** (empty name), **String** (REG_SZ), empty string; `scope=user` (the signed-in user's hive, not the Administrator account's).
- `HKCU\Software\Classes\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}\InprocServer32`, the same way: **default value**, **String**, empty string. This key works on computers with the newer Windows 11 menu. Versions up to 4.0.8 wrote only the first key.
- On a fresh 26H2 neither the `{86ca…}` and `{51668040…}` keys nor their `InprocServer32` subkeys exist. Apply creates all of them, undo deletes all of them (for each entry the engine saves the highest missing key in the snapshot and, after restoring the missing value, deletes the empty keys from `InprocServer32` up to the key with the identifier).
- Apply doesn't restart File Explorer. The menu changes after File Explorer restarts: use the `tools.restart-explorer` action or sign in again.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457): write and undo through the registry API (.NET `RegistryKey`), observation of the menu window.
- Test on a 26H2 VM with the newer Windows 11 menu, 2026-12-28 (Pro, build 26300.10251): comparison of the first key, the second key and both together (section "Observed effect").
- Second key: WinUtil code, `functions/private/Set-WinUtilClassicContextMenu.ps1`, since 2026-11-18 (https://github.com/ChrisTitusTech/winutil/pull/5253, accessed 2026-12-27). Only the key identifier is taken from it, not the code.

## Defaults on a fresh 26H2
Reading from the DSO-26H2-Home and DSO-26H2-Pro VMs, 2026-10-21: `HKU\<SID>\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}` **key missing**, `...\InprocServer32` **key missing** (Home and Pro identical).
Reading of 2026-12-27/28: `...\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}` **key missing** (Pro, builds 26300.9457 and 26300.10251; Home, build 26300.10251).

## Detection and undo
- Detection: default value of `InprocServer32` = empty REG_SZ in both places -> `Applied`; in only one -> `Partial`; missing keys or other values -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (missing value = deleting the value, and then the keys created by apply); `original` = `<RemoveEntry>` is only the fallback. A key that existed before the change stays. If the second key was already on the computer (for example from another tool), "Undo" leaves it, so with the newer Windows 11 menu the classic menu may remain.
- After an update from a version up to 4.0.8 an applied item has the state `Partial`. Applying it again adds the second key and its state from before the change to the same journal entry, and undo deletes both keys. Undo without applying again also restores the state from before the first change. Engine tests with an in-memory registry guard this.
- Observation from a scripted VM measurement (the `{86ca…}` key alone): after undo `{86ca…}` and `InprocServer32` were deleted, and after File Explorer restarted the Windows 11 menu came back. Their deletion by the engine was confirmed by the VM case of 2026-10-21 on Home and Pro (section "VM test").

## Risks and warnings
- `risk=caution`, `suggested=false`.
- Warning in the catalog: "The menu changes after you sign in again (or after you restart File Explorer in "Repairs and tools")."
- Beyond the notes in the program (in the technical details or only here): DSOptimizer doesn't restart File Explorer by itself (restarting is the `tools.restart-explorer` item); the entries in HKCU override the registration of the Windows 11 menu for this account, and undo restores the state from before the change.

## VM test
Since version 4.0.9 the case `ux-classic-context-menu` checks both keys: the state after apply, `KeyAbsentAfterUndo` for `{86ca…}`, `{51668040…}` and their `InprocServer32` subkeys, `NotWrittenTo` for the Administrator's HKCU. A run with two keys was not done yet; the runs below cover the `{86ca…}` key alone.

VM run of 2026-11-05 (build 26300.9457) on Windows 11 26H2 in English and Polish: `DSO-EN-Home` and `DSO-PL-Home` (Core), `DSO-EN-Pro` and `DSO-PL-Pro` (Professional), **Passed** on each: case `ux-classic-context-menu`. Full run on each VM: 861 passed, 0 failed, 25 skipped. Earlier runs on Polish Windows below.

Case `ux-classic-context-menu` (`Flow=Full`) in `tests/vm/cases.psd1`: `KeyAbsentAfterUndo` for `{86ca…}` and `{86ca…}\InprocServer32` (in `HKU\{UserSid}\…`), `NotWrittenTo` for the Administrator's HKCU. VM run on 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home and DSO-26H2-Pro – passed**, steps detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, the state after apply confirmed by an independent reading, final state = state before (`SnapshotDiff` empty). After undo the engine deleted both keys created by apply: `{86ca…}\InprocServer32` and `{86ca…}` (`KeyAbsentAfterUndo`). After apply the independent reading saw an empty default value (`Exists`, `String`, empty data) and detection `Applied`; after undo the key was missing and detection `NotApplied` (an empty default value and a missing key are distinguished). The Administrator's HKCU unchanged.

## Observed effect
The newer Windows 11 menu ("Customize menu", "App extensions", no "Show more options") is being turned on gradually: two VMs with the same build 26300.10251 had different menus. That is why the item writes both keys on every computer.

- **Pro** with the newer menu (`DSO-EN-Pro`, EditionID `Professional`), 2026-12-28, build 26300.10251. Method: right-click on the desktop and on a file on the desktop in the `dso` session, a screenshot and the window classes, a registry reading in each state. The `{86ca…}` key was written by DSOptimizer 4.0.8, the `{51668040…}` key was added by hand. Result, the same on the desktop and on the file: `{86ca…}` alone = still the Windows 11 menu, also after a File Explorer restart and after signing in again; both keys before a File Explorer restart = Windows 11 menu, after the restart = classic menu (`#32768`); `{51668040…}` alone after a restart = classic menu; no keys = Windows 11 menu.
- **Home** with the older menu (`DSO-PL-Home`, EditionID `Core`, "Show more options"), 2026-12-28, build 26300.10251: the `{86ca…}` key alone after signing in again = classic menu on the desktop.
- **Pro** (`DSO-EN-Pro`), 2026-12-27, build 26300.9457: after a File Explorer restart the classic menu appears with `{86ca…}` alone and with both keys together.
- **Pro** (`DSO-EN-Pro`) and **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, change and undo made with version 4.0.9, **older menu only** ("Show more options" / "Pokaż więcej opcji"). Result on the desktop and on a file: Windows 11 menu → classic menu → after undo the Windows 11 menu again, each time after a File Explorer restart. After an update from 4.0.8 the item shows "partially applied", and undo and applying again leave no keys behind.
- The newer menu couldn't be brought up in this run, so writing both keys with version 4.0.9 was not checked on it; the evidence for the newer menu is the measurement with the key added by hand (above).
- Undo without an entry in the history brings back the Windows 11 menu, but both empty CLSID keys stay in the registry.
- Not checked: both keys on Home with the newer menu.

Earlier observations (the `{86ca…}` key alone):
- **Home** (`DSO-26H2-Home`, EditionID `Core`), 2026-10-21. Method: right-click on the desktop in the `dso` session after File Explorer restarted, reading the class of the opened menu window. Result: with the key, a right-click on the desktop opens a window of class `#32768` (Win32 menu); without the key, `Microsoft.UI.Content.PopupWindowSiteBridge` opens (Windows 11 menu). After undo (both keys deleted) and a File Explorer restart, the Windows 11 menu comes back.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-10-21. Same method and same result.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-11-01, build 26300.9457. Method: a regular `.txt` file on the `dso` desktop, right-click on its icon after File Explorer restarted, reading the classes of the new windows (the screenshot confirms the file menu: Open, Edit, Properties). Result: before the change `Microsoft.UI.Content.PopupWindowSiteBridge` windows open (Windows 11 menu); with the key a window of class `#32768` opens (classic Win32 menu); after undo (both keys deleted) and a File Explorer restart the Windows 11 menu comes back.
- **Pro** and **Home** (`DSO-26H2-Pro`, EditionID `Professional`, and `DSO-26H2-Home`, EditionID `Core`), 2026-11-01, build 26300.9457, `dso` session. Method: a regular `.txt` file in the `dso-menu` folder inside Documents (not on the desktop) open in a File Explorer window, and a regular `.txt` file on the desktop, right-click on the file icon, reading the classes of the new windows (the screenshots confirm the file menu: Open, Edit, Properties). State before the change and with the key (after File Explorer restarted). Result, identical on both editions: a right-click on a file in a File Explorer window and on the desktop opens `Microsoft.UI.Content.PopupWindowSiteBridge` windows before the change (Windows 11 menu), and with the key a window of class `#32768` (classic Win32 menu). Undo was not repeated with this measurement on these two editions (observation after undo: the lines above). Not checked: a right-click on empty space in a folder or on a folder.
