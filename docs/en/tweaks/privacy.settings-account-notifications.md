<!-- source: docs/tweaks/privacy.settings-account-notifications.md sha256: a8b5b275f094bbc3d411e4a1496bf67a1df2d1f5e0e41bd429d11ccb1458b243 -->

# privacy.settings-account-notifications – Turn off account notifications in Settings

## Verdict for 26H2
In the program as a setting, risk: safe. The "Show notifications in Settings" toggle is changed by writing one value; a test on a 26H2 VM (Home and Pro) confirmed the toggle state. Evidence: toggle state in Settings; the content itself wasn't observed.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\SystemSettings\AccountNotifications` (in the engine `HKU\<SID of the signed-in user>`), value `EnableAccountNotifications`, **DWord**, set to `0`; `scope=user`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs, 2026-10-21: the `AccountNotifications` key exists, `EnableAccountNotifications` **none** (toggle on).

## Detection and undo
- Detection: all values from "What it changes" equal to the written ones -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it); `original` from the catalog is only a fallback.
- The `AccountNotifications` key existed before apply and stays.

## Risks and warnings
- `risk=safe`, `suggested=true`.
- No warnings in the catalog. The item doesn't lock the toggle (it writes the toggle's value, not a policy).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply, and after undo the state was the same as before the change. The `AccountNotifications` key stayed, the Administrator's HKCU unchanged.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: the "Pokaż powiadomienia w ustawieniach" (Show notifications in Settings) toggle in Settings (UI Automation) after a registry write. Result: toggle "wyłączone" (Off); after undo "włączone" (On). Evidence: toggle state in Settings; the content itself wasn't observed.
