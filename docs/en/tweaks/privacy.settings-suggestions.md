<!-- source: docs/tweaks/privacy.settings-suggestions.md sha256: 661bbabc140515d1358533fe86bb9bdc5d2841b9cc130c924a4d2ead04df6445 -->

# privacy.settings-suggestions – Turn off recommendations and offers in Settings

## Verdict for 26H2
In the program as a setting, risk: safe. The "Recommendations and offers in Settings" toggle (Privacy & security) is switched with three values; a test on a 26H2 VM (Home and Pro) confirmed the toggle state. Evidence: toggle state in Settings; the content itself wasn't observed.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager` (in the engine `HKU\<SID of the signed-in user>`), three **DWord** values set to `0`: `SubscribedContent-338393Enabled`, `SubscribedContent-353694Enabled`, `SubscribedContent-353696Enabled`; `scope=user`.
- After the three values are written the toggle shows "Off"; writing `1` = "On".
- Apply restarts nothing, and no restart is needed.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs, 2026-10-21: the `ContentDeliveryManager` key exists, all three values **none** (toggle on).

## Detection and undo
- Detection: all values from "What it changes" equal to the written ones -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it); `original` from the catalog is only a fallback.
- The `ContentDeliveryManager` key existed before apply and stays.

## Risks and warnings
- `risk=safe`, `suggested=true`.
- No warnings in the catalog. The item doesn't lock the toggle (it writes the toggle's values, not a policy).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply, and after undo the state was the same as before the change. The `ContentDeliveryManager` key stayed, the Administrator's HKCU unchanged.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: the "Rekomendacje i oferty w ustawieniach" (Recommendations and offers in Settings) toggle in Settings (UI Automation) after writing the three values. Result: toggle "wyłączone" (Off); after writing `1` "włączone" (On). Evidence: toggle state in Settings; the content itself wasn't observed.
