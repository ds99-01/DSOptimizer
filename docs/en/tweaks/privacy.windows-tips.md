<!-- source: docs/tweaks/privacy.windows-tips.md sha256: bd98761ed9aa329d2ffbe1b2c1ed3835353d3ac5695fc83eb7ff671534f3f957 -->

# privacy.windows-tips – Turn off Windows tips and suggestions

## Verdict for 26H2
In the program as a setting, risk: safe. The "Get tips and suggestions when using Windows" checkbox is changed by writing one value; a test on a 26H2 VM (Home and Pro) confirmed the checkbox state. Evidence: toggle state in Settings; the content itself wasn't observed.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager` (in the engine `HKU\<SID of the signed-in user>`), value `SubscribedContent-338389Enabled`, **DWord**, set to `0`; `scope=user`.
- The checkbox is in System > Notifications > Additional settings.
- The `DisableSoftLanding` policy had no effect (the checkbox stays selected), see `privacy.soft-landing.md`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs, 2026-10-21: `SubscribedContent-338389Enabled` = **1** (checkbox selected); `original` in the catalog = 1.

## Detection and undo
- Detection: all values from "What it changes" equal to the written ones -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it); `original` from the catalog is only a fallback.
- The `ContentDeliveryManager` key existed before apply and stays.

## Risks and warnings
- `risk=safe`, `suggested=true`.
- No warnings in the catalog. The item doesn't lock the checkbox (it writes the checkbox's value, not a policy); you can still change it by hand.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply, and after undo the state was the same as before the change. The value 1 from before the change came back, the Administrator's HKCU unchanged.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: the "Uzyskaj porady i sugestie podczas korzystania z systemu Windows" (Get tips and suggestions when using Windows) checkbox in Settings (UI Automation) after a registry write. Result: checkbox cleared; after undo selected. Evidence: toggle state in Settings; the content itself wasn't observed.
