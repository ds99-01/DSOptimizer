<!-- source: docs/tweaks/privacy.start-recommendations.md sha256: 6fab3b530b5755ad9f0bb5288c95f44beefcdf207319466d9859e59240701451 -->

# privacy.start-recommendations – Turn off tips and app suggestions in the Start menu

## Verdict for 26H2
In the program as a setting, risk: safe. The Start recommendations toggle is changed by writing one value; a test on a 26H2 VM (Home and Pro) confirmed the toggle state. Evidence: toggle state in Settings; the content itself wasn't observed. The Start menu had no content of this type, so no change is visible in the menu.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` (in the engine `HKU\<SID of the signed-in user>`), value `Start_IrisRecommendations`, **DWord**, set to `0`; `scope=user`.
- Settings shows the new state right away; the catalog describes the Start menu view (based on the observation on the VM after restarting File Explorer and killing SearchHost and StartMenuExperienceHost) as visible after you sign in again. Apply doesn't restart anything; whether `tools.restart-explorer` alone is enough wasn't checked (the note says "restarting File Explorer alone may not be enough").
- The item doesn't hide the "Recommended" ("Recent") section with recent files: `privacy.start-recommended-section` does that.
- On Home, after the first restart with the network on, a new version of the Start menu turned on; the registry value doesn't change.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- Test on a 26H2 Pro VM, 2026-12-27/28 (build 26300.10251, local account): the Start menu and the toggle in Settings after the write.
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs, 2026-10-21: the `Explorer\Advanced` key exists, `Start_IrisRecommendations` **none** (toggle on).

## Detection and undo
- Detection: all values from "What it changes" equal to the written ones -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it); `original` from the catalog is only a fallback.
- The `Explorer\Advanced` key existed before apply and stays.

## Risks and warnings
- `risk=safe`, `suggested=true`.
- No warnings in the catalog. Note in the catalog: "The change takes effect after you sign in again; restarting File Explorer alone may not be enough."
- The effect of restarting File Explorer alone (`tools.restart-explorer`) wasn't checked. Not checked on 25H2.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply, and after undo the state was the same as before the change. The `Explorer\Advanced` key stayed, the Administrator's HKCU unchanged.

## Observed effect
- **Pro** (English Windows) and **Home** (Polish Windows), 2026-12-28, build 26300.10251, with network. Method: change made with version 4.0.9, a screenshot of the Start menu before the change, right after applying, after restarting File Explorer and after signing in again. Result: no visible effect, because the Start menu had no tips or suggestions even before the change. That is why the item has no `effectAfter` field and the note about signing in again stays.
- **Pro** (English Windows), 2026-12-27/28, build 26300.10251. Result: only "Show tips and app recommendations" in the Start menu settings gets cleared, and the "Recent" section with recent files stays. Not measured on Home with this build.
- **Home** and **Pro** (same result), Polish Windows, 2026-10-21. Method: the recommendations toggle in Settings (Personalization > Start; UI Automation) after a registry write and restarting File Explorer. Result: toggle "wyłączone" (Off); the Start menu had no content of this type, so no change is visible in the menu. Evidence: toggle state in Settings; the content itself wasn't observed.
