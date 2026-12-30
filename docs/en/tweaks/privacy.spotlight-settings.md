<!-- source: docs/tweaks/privacy.spotlight-settings.md sha256: 708219f01dab361fe9e442ddb45d1868f4557b16b2369086387f1062ff4f80b5 -->

# privacy.spotlight-settings – Spotlight in Settings (DisableWindowsSpotlightOnSettings)

## Verdict for 26H2
Not in the program: no effect to show.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: `HKCU\Software\Policies\Microsoft\Windows\CloudContent`, `DisableWindowsSpotlightOnSettings`, DWord, `1`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: value `DisableWindowsSpotlightOnSettings`: none (Home and Pro).

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: writing the policy, checking Settings, restarting the VM. Result: **no effect**, also after restarting the VM.
