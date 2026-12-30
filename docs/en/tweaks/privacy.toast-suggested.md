<!-- source: docs/tweaks/privacy.toast-suggested.md sha256: 6303dc012da9821c57e507664006de873477facb81cb373b8e0927438d473feb -->

# privacy.toast-suggested – Turn off system suggestion notifications

## Verdict for 26H2
In the program as a setting, risk: safe. Writing one value adds the system suggestion sender ("Suggested" in English Windows) to the notification sender list (System > Notifications) with its toggle off; a test on a 26H2 VM (Home and Pro) confirmed the toggle state. Evidence: toggle state in Settings; the content itself wasn't observed.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.Suggested` (in the engine `HKU\<SID of the signed-in user>`), value `Enabled`, **DWord**, set to `0`; `scope=user`.
- The effect is visible in a newly opened Settings window, without restarting File Explorer and without signing in again.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-11-07 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET) and observation of the notification sender list in Settings (UI Automation, screenshots).
- Win11Debloat: https://github.com/Raphire/Win11Debloat (branch master), file `Regfiles/Disable_Windows_Suggestions.reg`, lines 34–36; accessed 2026-11-06.
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (English Windows), 2026-11-07: the `Windows.SystemToast.Suggested` key and the `Enabled` value: **none** (the sender isn't in the list).

## Detection and undo
- Detection: `Enabled` = DWORD 0 -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal: the previous value, and if there was none, it deletes the value together with the `Windows.SystemToast.Suggested` key if apply created that key; `original` from the catalog (`<RemoveEntry>`) is only a fallback.
- On a fresh VM the `Notifications\Settings` key wasn't there right after sign-in; Windows created it a few minutes later (in the VM test together with the first system notification). If it existed before apply, it stays after undo; if apply created it and it is empty, undo removes it together with the sender key.
- If apply created the `Notifications\Settings` key and it holds other entries at the time of undo (for example written by Windows), undo removes the value and the empty sender key, and the `Notifications\Settings` key stays; the undo succeeds, and the program reports a warning that the key remained after undo because it isn't empty.

## Risks and warnings
- `risk=safe`, `suggested=true`: turns off one notification category; no loss of function was observed.
- No warnings in the catalog.
- The Polish name of this sender wasn't read (the sender appears only after the write, and the list in Settings was viewed only on English Windows), so the program's Polish texts describe it without a name.

## VM test
Windows 11 26H2 (build 26300.9457), first runs on 2026-11-08:
- Polish Pro: **Passed**.
- English Home: the first run failed after the undo. The cause was an assumption in the test, not the item's behavior: the test assumed that the `Notifications\Settings` key exists before the change, while on a fresh VM it wasn't there right after sign-in. After the test was fixed: **Passed**.
- English Pro: the same error in the first run. The fixed test was not rerun on this version.

## Observed effect
- **Home** and **Pro** (same result), English Windows, 2026-11-07. Method: the sender list on the `ms-settings:notifications` page in a newly opened Settings window (UI Automation, screenshots). Result: before the write the "Suggested" sender wasn't in the list; after the write it was there with its toggle off; after undo it was gone again. Evidence: toggle state in Settings; the content itself wasn't observed.
- Not checked: the "Suggested" notification itself. It didn't appear on the VM in any phase, so "notification shown / not shown" wasn't compared; the effect is indirect (the sender's state in the list).
