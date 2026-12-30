<!-- source: docs/tweaks/privacy.recommended-personalized-sites.md sha256: 032fcf327326e294203ed4326684df557f7b71f1b571b807e120a0a34d2875f8 -->

# privacy.recommended-personalized-sites – Personalized websites in Recommended (HideRecommendedPersonalizedSites)

## Verdict for 26H2
Not in the program: can't be observed (local account, no websites in the section), and the effect is included in the `privacy.start-recommended-section` item, which hides the whole "Recommended" section.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: `HKLM\SOFTWARE\Policies\Microsoft\Windows\Explorer`, `HideRecommendedPersonalizedSites`, DWord, `1`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: value `HideRecommendedPersonalizedSites`: none (Home and Pro).

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: writing the policy and checking the Recommended section after restarting File Explorer. Result: **can't be observed**, because the local account has no websites in the section.
