<!-- source: docs/tweaks/privacy.widgets.md sha256: db0ec46f6e09534284d70bf61c7890dc6621d5a70da0a26eb1c71060be3c3f84 -->

# privacy.widgets – Turn off Widgets

## Verdict for 26H2
In the program as a setting, risk: safe. A test on a 26H2 VM (Home and Pro) showed a real effect. Documented by Microsoft in Policy CSP (Pro and higher, Home isn't listed); on Home the evidence is the VM test.

## What it changes
- `HKLM\SOFTWARE\Policies\Microsoft\Dsh`, value `AllowNewsAndInterests`, **DWord**, set to `0`; `scope=machine`.
- On a fresh 26H2 neither the value nor the `Dsh` key exists. Apply creates the key, undo deletes the value and the empty `Dsh` key created by apply.
- Apply doesn't restart File Explorer. The Widgets button disappears from the taskbar after File Explorer restarts: use the `tools.restart-explorer` action or sign in again. The board is blocked right away.
- The user variant considered, `HKCU\...\Explorer\Advanced\TaskbarDa`, isn't in the program, because the system blocks the write (see `privacy.widgets-taskbar-da.md`).

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457): mechanism read from the toggle in Settings and from changing the policy through the registry API (.NET `RegistryKey`).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs, 2026-10-21: `HKLM\SOFTWARE\Policies\Microsoft\Dsh` **key missing**, `AllowNewsAndInterests` **no value** (Home and Pro identical).

## Detection and undo
- Detection: `AllowNewsAndInterests` = DWORD 0 -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting the value and the `Dsh` key that was created during apply); `original` = `<RemoveEntry>` is only a fallback.

## Risks and warnings
- `risk=safe`, `suggested=true`.
- No warnings in the catalog. The `effectAfter` = `explorerRestart` field says that the button disappears only after File Explorer restarts.
- Restarting File Explorer is the `tools.restart-explorer` item. After the change the "Widgets" toggle in Settings is grayed out (the policy locks it and this can't be avoided).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply, and after undo the state was the same as before the change. The `Dsh` key created by apply doesn't exist after undo.

## Observed effect
- **Pro** (English Windows) and **Home** (Polish Windows), 2026-12-28, build 26300.10251, change and undo made with version 4.0.9: the button disappears from the taskbar after restarting File Explorer, and after undo and another restart it comes back.
- **Home** and **Pro** (same result), Polish Windows, 2026-10-21. Method: reading Settings (UI Automation), screenshots, the Win+W keys. Result after writing `AllowNewsAndInterests` = 0: Win+W doesn't open the board, and the "Widżety" (Widgets) toggle in Settings is grayed out and off. The taskbar button disappears after File Explorer restarts (without a restart it's still visible, although the board is blocked). After undo Win+W opens the board again, the toggle is active, and the button comes back after File Explorer restarts.
