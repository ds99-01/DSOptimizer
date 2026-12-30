<!-- source: docs/tweaks/privacy.spotlight.md sha256: 3b0aa070e1961e4feab7df917db93ad0234b59d1c350e98635d22d954b09ce8e -->

# privacy.spotlight – Turn off Windows spotlight (pictures of the day)

## Verdict for 26H2
In the program as a setting, risk: caution, with a warning. It is not one of the suggested items. There is an effect: the desktop background stops being a picture of the day. Undo removes the policy, but doesn't bring back the "Windows spotlight" background. The warning in the catalog says that the pictures of the day have to be chosen again in Settings > Personalization > Background.

## What it changes
- `HKCU\Software\Policies\Microsoft\Windows\CloudContent` (in the engine `HKU\<SID of the signed-in user>`), value `DisableWindowsSpotlightFeatures`, **DWord**, set to `1`; `scope=user`.
- Windows spotlight is the daily pictures from Microsoft on the desktop, with captions and links to Bing.
- The effect is visible right away, without restarting File Explorer and without signing in again.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- Microsoft (ADMX/CSP `Experience/AllowWindowsSpotlight`) lists this policy for Enterprise and Education, not for Pro. On the 26H2 VM, however, the effect on the desktop was the same on Home and Pro, so the observation counts.

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: neither the user's `...\Policies\Microsoft\Windows\CloudContent` key nor the value exists (Home and Pro); desktop background = "W centrum uwagi Windows" (Windows spotlight).

## Detection and undo
- Detection: `DisableWindowsSpotlightFeatures` = DWORD 1 -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it) and deletes the `CloudContent` key if apply created it (empty).
- **Undo doesn't restore the background**: after undo the background stays "Picture". The registry returns to the state from before the change, but the background choice in Settings doesn't.

## Risks and warnings
- `risk=caution` (undo doesn't restore the whole effect), `suggested=false`.
- Warning in the catalog: "Undo doesn't bring back the pictures of the day. Choose them again in Settings > Personalization > Background."
- The effect on the lock screen on Home and Pro wasn't checked; Microsoft's description also covers the lock screen but lists only Enterprise and Education.
- Choosing "Windows spotlight" again after undo wasn't checked: Windows on the VM isn't activated, and that blocks personalization.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply, and after undo the state was the same as before the change. The write went to the signed-in user's registry, not to the process's HKCU, and the `CloudContent` key doesn't exist after undo.
- The test checks the registry, not the background (background: observation below).

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: screenshots of the desktop background and Settings before writing the policy, after writing it and after undo. Result: the background switches from "W centrum uwagi Windows" (Windows spotlight) to "Obraz" (Picture) (the "Dowiedz się więcej o tym zdjęciu" (Learn about this picture) icon disappears); **after undo the background stays "Obraz" (Picture)**. The lock screen couldn't be checked (Windows isn't activated, which blocks personalization).
