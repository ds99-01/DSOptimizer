<!-- source: docs/tweaks/privacy.tailored-experiences.md sha256: b8798baf027e9ab7e53805ffe647a5cfd41a723baadb4cee3b2b3bfb07b214e3 -->

# privacy.tailored-experiences – Turn off personalized offers

## Verdict for 26H2
In the program as a setting, risk: safe. The "Personalized offers" toggle is changed by writing one value; a test on a 26H2 VM (Home and Pro) confirmed that the toggle matches the value. Evidence: toggle state in Settings; the content itself wasn't observed.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy` (in the engine `HKU\<SID of the signed-in user>`), value `PersonalizedOffersEnabled`, **DWord**, set to `0`; `scope=user`.
- Turning the toggle on writes `1`.

### Working alternative (described, without its own catalog item)
`HKCU\Software\Policies\Microsoft\Windows\CloudContent`, `DisableTailoredExperiencesWithDiagnosticData` = DWORD 1: on Home and Pro it shows a banner saying the settings are managed by your organization and grays out the "Personalized offers" toggle. It doesn't go into the catalog, because it takes away the user's ability to switch the toggle (we don't take the choice away).

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs, 2026-10-21: the `Privacy` key exists, `PersonalizedOffersEnabled` **none** (toggle off). Detection (value = DWORD 0) will therefore show `NotApplied`, even though the toggle is already off; apply writes an explicit `0`.

## Detection and undo
- Detection: all values from "What it changes" equal to the written ones -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it); `original` from the catalog is only a fallback.
- The `Privacy` key existed before apply and stays.

## Risks and warnings
- `risk=safe`, `suggested=true`.
- No warnings in the catalog. Note in the catalog: "On a new Windows installation the toggle for these offers is usually already off."

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply, and after undo the state was the same as before the change. After undo the `PersonalizedOffersEnabled` value again doesn't exist, the `Privacy` key stayed.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: the "Spersonalizowane oferty" (Personalized offers) toggle in Settings (UI Automation) after a registry write. Result: the toggle matches the written value (no value = off, `1` = on). Evidence: toggle state in Settings; the content itself wasn't observed.
