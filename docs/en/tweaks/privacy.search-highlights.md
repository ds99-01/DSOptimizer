<!-- source: docs/tweaks/privacy.search-highlights.md sha256: ad35d9ed69c828ebcfa5366cca40dfece1c40b45bfc38293664556731b020409 -->

# privacy.search-highlights – search highlights (EnableDynamicContentInWSB)

## Verdict for 26H2
Not ported: no effect to show. The search home page (Win+S) has no highlights even before the change, and Settings has no toggle.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: `HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search`, `EnableDynamicContentInWSB`, DWord, `0`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: value `EnableDynamicContentInWSB`: none (Home and Pro).

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: a screenshot of the search home page (Win+S) and a check of Settings before writing the policy, and after writing it and restarting File Explorer. Result: **no effect to show**. There are no highlights either before or after, and Settings has no toggle.
