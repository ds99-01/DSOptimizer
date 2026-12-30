<!-- source: docs/tweaks/privacy.welcome-experience.md sha256: 68921fe66901307aaed8eaa0b3d00af8da42cf0dca9e639b4cb8fc0a270b022d -->

# privacy.welcome-experience – "Show the Windows welcome experience" and "Suggest ways…" (removed settings)

## Verdict for 26H2
Not ported: these settings don't exist in 26H2. "Additional settings" (System > Notifications) has only the tips checkbox (`privacy.windows-tips`). So there is nothing to switch and nothing to observe.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: the "Show the Windows welcome experience" and "Suggest ways…" settings (they don't exist in 26H2, so there is no value to write).

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: neither checkbox is in Settings (Home and Pro).

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: checking System > Notifications > Additional settings (UI Automation). Result: there is only the tips and suggestions checkbox; these two settings are missing.
