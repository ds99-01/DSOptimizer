<!-- source: docs/tweaks/privacy.spotlight-third-party.md sha256: aed7b4813d88b11c90a5ecfb720f043977ea773d350463eaa9830aafbab1ab53 -->

# privacy.spotlight-third-party – Third-party Spotlight suggestions (DisableThirdPartySuggestions)

## Verdict for 26H2
Not in the program: no effect to show.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: `HKCU\Software\Policies\Microsoft\Windows\CloudContent`, `DisableThirdPartySuggestions`, DWord, `1`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: value `DisableThirdPartySuggestions`: none (Home and Pro).

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: writing the policy, checking Start and Settings. Result: **no effect**.
