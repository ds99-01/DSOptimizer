<!-- source: docs/tweaks/privacy.soft-landing.md sha256: fe1b1d9258fdd50d103ce55b90ab16cd910cc172504ad00c4802fc81b28b2f4e -->

# privacy.soft-landing – Windows tips, policy (DisableSoftLanding)

## Verdict for 26H2
Not in the program: no effect, the tips checkbox is still active and selected. Tips are turned off by the `privacy.windows-tips` item (the checkbox in the notification settings).

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: `HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent`, `DisableSoftLanding`, DWord, `1`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: value `DisableSoftLanding`: none (Home and Pro).

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: writing the policy, checking the tips checkbox in Settings. Result: **no effect**, the "Uzyskaj porady i sugestie…" (Get tips and suggestions…) checkbox is still active and selected.
