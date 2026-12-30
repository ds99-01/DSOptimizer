<!-- source: docs/tweaks/privacy.edge-newtab-content.md sha256: 0b61d64bd297d734f48226ecb8d3984c31c81e96f99ca147d4510a6a2a3b3db2 -->

# privacy.edge-newtab-content – Hide MSN content and default tiles on the Edge new tab page

## Verdict for 26H2
In the program as a setting, risk: safe. It is not one of the suggested items. Two Edge policies, each with a separately observed effect; a test on a 26H2 VM (Home and Pro) showed that the MSN feed disappears from the new tab page (`NewTabPageContentEnabled`) and that of the default tiles only Microsoft 365 remains (`NewTabPageHideDefaultTopSites`). Not suggested, because Edge treats these settings as policies managed by your organization.

## What it changes
- `HKLM\SOFTWARE\Policies\Microsoft\Edge`, two **DWord** values: `NewTabPageContentEnabled` set to `0` and `NewTabPageHideDefaultTopSites` set to `1`; `scope=machine`.
- On a fresh 26H2 there's no `Edge` key (the `HKLM\SOFTWARE\Policies\Microsoft` key exists). Apply creates the key; "Detection and undo" describes what happens to it on undo.
- No Windows restart. In the test Edge was started again in every phase; whether an already open Edge window shows the change right away wasn't checked.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-11-07 (build 26300.9457, Windows not activated, local account, with network): write through the registry API (.NET) and observation of the `edge://newtab` page (UI Automation, screenshots), plus reading the `edge://policy` table.
- Microsoft Edge policy pages (MS Learn, accessed 2026-11-07; both: path `SOFTWARE\Policies\Microsoft\Edge`, `REG_DWORD`, not marked as deprecated, not limited to domain-joined or MDM-managed computers):
  - policy index: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies (ms.date 2026-11-04);
  - `NewTabPageContentEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/newtabpagecontentenabled (ms.date 2026-05-20): "If you disable this policy, Microsoft Edge doesn't display Microsoft content on the new tab page."; the policy covers "all profile types, namely unsigned local user profiles, profiles signed in using a Microsoft Account"; accessed 2026-12-30: "Applies to a profile that is signed in with a Microsoft account: No";
  - `NewTabPageHideDefaultTopSites`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/newtabpagehidedefaulttopsites (ms.date 2026-05-20): "If you set this policy to true, the default top site tiles are hidden."; accessed 2026-12-30: "Applies to a profile that is signed in with a Microsoft account: No".
- Win11Debloat: https://github.com/Raphire/Win11Debloat (branch master), files `Config/Features.json` lines 540–544 and `Regfiles/Disable_Edge_Ads_And_Suggestions.reg` lines 2–16; accessed 2026-11-06.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (English Windows), 2026-11-07: the `HKLM\SOFTWARE\Policies\Microsoft` key exists, the `HKLM\SOFTWARE\Policies\Microsoft\Edge` key and both values: **none** (the new tab page shows the MSN feed and six default tiles).

## Detection and undo
- Detection: all values from "What it changes" equal to the written ones -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it) and deletes the `Edge` key if apply created it and it's empty; when it holds values of another Edge item, the key stays and the program reports this with a warning. `original` from the catalog (`<RemoveEntry>`) is only a fallback.
- The `HKLM\SOFTWARE\Policies\Microsoft` key existed before apply and stays.
- The `Edge` key is shared with other Edge items (for example `privacy.edge-shopping-recommendations`); when it existed before apply with another item's values, undo keeps the key and those values. A separate VM test checks this.

## Risks and warnings
- `risk=safe`, `suggested=false`: MSN content and the default tiles disappear; no loss of a function was observed.
- No warnings in the catalog. Note in the catalog: "If Edge is signed in with a Microsoft account, the change may not work; this wasn't checked." Organization notice in the program (`organizationNotice` = `edge`): "Edge treats these settings as managed by your organization and won't let you change them."
- This notice is based on the `edge://policy` table: both policies as Platform, Device, Mandatory, status OK. A notice about management by your organization next to the new tab settings wasn't read (the wording of the new tab settings wasn't read in English or in Polish); with other Edge policies such a notice appears next to the locked setting (`privacy.edge-shopping-recommendations`).
- Microsoft 365 stays among the tiles. Tiles added by the user weren't checked.

## VM test
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** on Home (English Windows) and Pro (English and Polish Windows). The test detected the state before the change (`NotApplied`), applied the item (`Applied`), undid it and detected `NotApplied` again. This tests the write and undo; the effect is described in "Observed effect".
- A separate test checked that undoing this item keeps the `Edge` key and the `EdgeShoppingAssistantEnabled` value written earlier: **Passed** on the same versions.

## Observed effect
Edge started again in every phase with the `--no-first-run` flag (without it the welcome screen covered the page). The `edge://newtab` page and the `edge://policy` table were read (UI Automation, screenshots) before the write, after the write and after undo. The MSN content and the tile names were in Polish on both VMs (location by IP address).
- **Home** (English Windows), 2026-11-07.
  - `NewTabPageContentEnabled` (Edge 152.0.4191.66 before and after the write, 157.0.4341.42 after undo). Before the write the MSN feed (articles, product ads); after the write there's no feed (UI Automation elements 219 → 72); after undo the feed comes back. In `edge://policy`: `false`, Platform, Device, Mandatory, status OK.
  - `NewTabPageHideDefaultTopSites` (Edge 157.0.4341.42). Before the write the tiles Microsoft 365, Booking.com, Allegro, Rtv Euro Agd, Mediamarkt, LinkedIn; after the write only Microsoft 365. In `edge://policy`: `true`, Platform, Device, Mandatory, status OK. The phase after undo wasn't read on Home, because other windows covered Edge.
- **Pro** (English Windows), 2026-11-07.
  - `NewTabPageContentEnabled` (Edge 152.0.4191.66 before the write, 157.0.4341.42 after the write and after undo). Same result as on Home (UI Automation elements 218 → 71), also in `edge://policy`.
  - `NewTabPageHideDefaultTopSites`, two attempts. In the first one, six tiles before the write and one after it; another window covered `edge://policy`. In the second one (Edge 152.0.4191.66), only Microsoft 365 after the write and the same six tiles as on Home after undo; `edge://policy` as on Home.
- Not checked: an Edge profile signed in with a Microsoft account. The `NewTabPageContentEnabled` page contradicts itself here: the description covers profiles with a Microsoft account, but the "Applies to…" line says "No".
- Not checked: the wording of the new tab settings in Edge and whether a notice about management by your organization appears next to them.
