<!-- source: docs/tweaks/ux.classic-context-menu.md sha256: f8089560c3ee2f876b6d9ef46652d785be9585f8cd148d13c33e0db49d514c11 -->

# ux.classic-context-menu – Bring back the classic right-click menu

## Verdict for 26H2
In the program as a setting, risk: caution. A test on a 26H2 VM (Home and Pro) showed a real effect. There is no MS documentation for these keys in our source; the evidence is the VM test (observation below). Since version 4.0.9 the item writes two keys, because the newer Windows 11 menu doesn't react to the first one alone. The item is manual: `suggested=false`.

## What it changes
- `HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32`, **default value** (empty name), **String** (REG_SZ), empty string; `scope=user` (the signed-in user's hive, not the Administrator account's).
- `HKCU\Software\Classes\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}\InprocServer32`, the same way: **default value**, **String**, empty string. This key works on computers with the newer Windows 11 menu. Versions up to 4.0.8 wrote only the first key.
- On a fresh 26H2 neither the `{86ca…}` and `{51668040…}` keys nor their `InprocServer32` subkeys exist. Apply creates all of them, undo deletes all of them (for each entry the engine saves the highest missing key in the snapshot and, after restoring the missing value, deletes the empty keys from `InprocServer32` up to the key with the identifier).
- Apply doesn't restart File Explorer. The menu changes after File Explorer restarts: use the `tools.restart-explorer` action or sign in again.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457): write and undo through the registry API (.NET `RegistryKey`), observation of the menu window.
- Test on a 26H2 VM with the newer Windows 11 menu, 2026-12-28 (Pro, build 26300.10251): comparison of the first key, the second key and both together (section "Observed effect").
- Second key: WinUtil code, `functions/private/Set-WinUtilClassicContextMenu.ps1`, since 2026-11-18 (https://github.com/ChrisTitusTech/winutil/pull/5253, accessed 2026-12-27). Only the key identifier is taken from it, not the code.
- https://blogs.windows.com/windowsdeveloper/2021/07/19/extending-the-context-menu-and-share-dialog-in-windows-11/ – Microsoft, 2021-07-19, accessed 2026-10-20: "Show more options" opens the Windows 10 menu. The post doesn't describe bringing this menu back permanently.

## Defaults on a fresh 26H2
Reading from the Home and Pro VMs, 2026-10-21: `HKU\<SID>\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}` **key missing**, `...\InprocServer32` **key missing** (Home and Pro identical).
Reading of 2026-12-27/28: `...\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}` **key missing** (Pro, builds 26300.9457 and 26300.10251; Home, build 26300.10251).

## Detection and undo
- Detection: default value of `InprocServer32` = empty REG_SZ in both places -> `Applied`; in only one -> `Partial`; missing keys or other values -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (missing value = deleting the value, and then the keys created by apply); `original` = `<RemoveEntry>` is only the fallback. A key that existed before the change stays. If the second key was already on the computer (for example from another tool), "Undo" leaves it, so with the newer Windows 11 menu the classic menu may remain.
- After an update from a version up to 4.0.8 an applied item has the state `Partial`. Applying it again adds the second key and its state from before the change to the same journal entry, and undo deletes both keys. Undo without applying again also restores the state from before the first change. Engine tests with an in-memory registry check this.

## Risks and warnings
- `risk=caution`, `suggested=false`.
- No warnings in the catalog. Note in the catalog: "Microsoft doesn't document this setting; a test confirmed it on the desktop and on files." The `effectAfter` = `explorerRestart` field says that the menu changes only after File Explorer restarts.
- DSOptimizer doesn't restart File Explorer by itself (the `tools.restart-explorer` item does that). The entries in HKCU override the registration of the Windows 11 menu for this account, and undo restores the state from before the change.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version, but only for the `{86ca…}` key alone.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied` (an empty default value, confirmed by an independent reading), after undo `NotApplied`. Undo deleted both keys created by apply, `{86ca…}` and `{86ca…}\InprocServer32`. The Administrator account's HKCU didn't change.
- Since version 4.0.9 the automatic test checks both keys, but such a run **was not done yet**. The change and undo with version 4.0.9 were observed separately (below).

## Observed effect
The newer Windows 11 menu ("Customize menu", "App extensions", no "Show more options") is being turned on gradually: two VMs with the same build 26300.10251 had different menus. That is why the item writes both keys on every computer.

- **Pro** with the newer menu, 2026-12-28, build 26300.10251. Method: right-click on the desktop and on a file on the desktop, a screenshot and the window classes, a registry reading in each state. DSOptimizer 4.0.8 wrote the `{86ca…}` key, the `{51668040…}` key was added by hand. Result, the same on the desktop and on the file: `{86ca…}` alone = still the Windows 11 menu, also after a File Explorer restart and after signing in again; both keys before a File Explorer restart = Windows 11 menu, after the restart = classic menu (`#32768`); `{51668040…}` alone after a restart = classic menu; no keys = Windows 11 menu.
- **Home** with the older menu ("Show more options"), 2026-12-28, build 26300.10251: the `{86ca…}` key alone after signing in again = classic menu on the desktop.
- **Pro**, 2026-12-27, build 26300.9457: after a File Explorer restart the classic menu appears with `{86ca…}` alone and with both keys together.
- **Pro** (English Windows) and **Home** (Polish Windows), 2026-12-28, build 26300.10251, change and undo made with version 4.0.9, **older menu only** ("Show more options" / "Pokaż więcej opcji"). Result on the desktop and on a file: Windows 11 menu → classic menu → after undo the Windows 11 menu again, each time after a File Explorer restart. After an update from 4.0.8 the item shows "partially applied", and undo and applying again leave no keys behind.
- The newer menu couldn't be brought up in this run, so writing both keys with version 4.0.9 was not checked on it; the evidence for the newer menu is the measurement with the key added by hand (above).
- Undo without an entry in the history brings back the Windows 11 menu, but both empty CLSID keys stay in the registry.
- Not checked: both keys on Home with the newer menu.

Earlier observations (the `{86ca…}` key alone):
- **Home** and **Pro**, 2026-10-21. Method: right-click on the desktop after File Explorer restarted, reading the class of the opened menu window. Result, the same on both: with the key, a window of class `#32768` opens (classic Win32 menu); without the key, `Microsoft.UI.Content.PopupWindowSiteBridge` (Windows 11 menu). After undo and a File Explorer restart, the Windows 11 menu comes back.
- **Pro** and **Home**, 2026-11-01, build 26300.9457. Method: right-click on a `.txt` file on the desktop and in a File Explorer window (a folder in Documents) after File Explorer restarted, reading the classes of the new windows and screenshots. Result, the same on both: the Windows 11 menu before the change, the classic menu with the key. The return of the Windows 11 menu after undo was checked in this measurement only on Pro, on a file on the desktop. Not checked: a right-click on empty space in a folder or on a folder.
