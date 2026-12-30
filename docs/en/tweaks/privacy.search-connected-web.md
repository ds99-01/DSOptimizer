<!-- source: docs/tweaks/privacy.search-connected-web.md sha256: 7cbb9c6bdd01a1a8b86b1ef041f9def57ae63496ff08baebabb9300d8136cfca -->

# privacy.search-connected-web – ConnectedSearchUseWeb policy

## Verdict for 26H2
Not ported: no effect on 26H2. After setting `ConnectedSearchUseWeb` = 0, Bing is still in the search results. The working mechanisms are described in `privacy.search-web-results.md`.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: `HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search`, `ConnectedSearchUseWeb`, DWord, `0`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: value `ConnectedSearchUseWeb`: none (Home and Pro).

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: writing the policy, restarting File Explorer and SearchHost, search results for the phrase "pogoda" (weather). Result: **no effect**, Bing still in the results.
