<!-- source: docs/tweaks/privacy.search-web-results.md sha256: 14090fd2a93468c0a69ea55692603b9c90b5efc642c594a31bf132cb45ed9400 -->

# privacy.search-web-results – Turn off web results in Windows search

## Verdict for 26H2
In the program as a setting, risk: safe. A test on a 26H2 VM (Home and Pro) showed a real effect. No Microsoft documentation for either value; evidence: VM test (observation below).

In releases after 4.0.8 the item sets two values. Up to 4.0.8 it set only `IsGlobalWebSearchProviderToggleEnabled`, which controls a toggle that Windows shows in the European Economic Area (EEA). On a VM with the region set to the United States it changed nothing, also after a restart. `BingSearchEnabled` = 0 turns off Bing results in the US and PL regions.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Search` (in the engine `HKU\<SID of the signed-in user>`), value `BingSearchEnabled`, **DWord**, set to `0`; `scope=user`. The main value: it works inside and outside the EEA. Side effect: search highlights disappear from the search start page (picture of the day, quiz, trending searches).
- `HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings` (in the engine `HKU\<SID of the signed-in user>`), value `IsGlobalWebSearchProviderToggleEnabled`, **DWord**, set to `0`; `scope=user`. This is the state of the "Let search apps show results" toggle (Privacy & security > Search).
- `IsGlobalWebSearchProviderToggleEnabled` turns off all providers of web results in the EEA and stays in the item so that the toggle in Settings shows the same state. Neither value locks the toggle or touches the File Explorer search box.
- The effect is immediate: web results disappear right after you apply the change, without restarting File Explorer and without signing in again (measured 2026-12-28 on Pro and Home). Apply restarts nothing, and the item has no `effectAfter` field.

### Working alternatives (described, without their own catalog items)
Both gave the same effect (Bing results disappear) on Home and Pro with the PL region, after restarting File Explorer:
- `...\SearchSettings\WebSearchProviders`, value `Microsoft.BingSearch_8wekyb3d8bbwe!App` = DWORD 0 (1 by default): narrower, only the Bing provider.
- `HKCU\Software\Policies\Microsoft\Windows\Explorer` `DisableSearchBoxSuggestions` = DWORD 1: a policy; according to Microsoft it also turns off the history of the File Explorer search box.

On a VM with the US region (2026-11-16) `DisableSearchBoxSuggestions` took effect only after signing in again.

Not working (see the separate documents): `ConnectedSearchUseWeb` (`privacy.search-connected-web.md`), `DisableWebSearch` (`privacy.search-disable-web-search.md`).

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457): the toggle in Settings, write through the registry API, search results for the phrase "pogoda" (weather).
- Test on 26H2 Home VMs, English with the US region and Polish with the PL region, 2026-11-16 (build 26300.9457): write through the registry API, search results before and after, also after a restart.
- Test on 26H2 Pro (English Windows) and Home (Polish Windows) VMs, 2026-12-28 (build 26300.10251): change made with version 4.0.9, search results right after applying.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs, 2026-10-21: the `Search` key exists, `BingSearchEnabled` **no value**; the `SearchSettings` key exists, `IsGlobalWebSearchProviderToggleEnabled` **no value** (toggle on); `WebSearchProviders\Microsoft.BingSearch_8wekyb3d8bbwe!App` = 1.

## Detection and undo
- Detection: both values = DWORD 0 -> `Applied`; either value missing or different -> `NotApplied`. Anyone who applied the item in 4.0.8 will see it as not applied after the update, because `BingSearchEnabled` is missing.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it; the `Search` and `SearchSettings` keys existed before apply and stay); `original` = `<RemoveEntry>` is only a fallback.

## Risks and warnings
- `risk=safe`, `suggested=true`.
- No warnings in the catalog. Note in the catalog: "The picture of the day, the quiz and trending searches also disappear from the search screen."
- In the EEA the item turns off all providers of web results.
- Not checked: a Microsoft account and the US region on the Pro edition.

## VM test
Windows 11 26H2 (build 26300.9457):
- Both values, 2026-11-16: **Passed** on English Pro, Polish Pro and English Home. The `Search` and `SearchSettings` keys stay after undo, the Administrator's HKCU unchanged.
- The earlier version of the item (only the `IsGlobalWebSearchProviderToggleEnabled` value), Home and Pro, 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. Details from 2026-10-21: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply, and after undo the state was the same as before the change.

## Observed effect
- **Pro** (English Windows, phrase "weather") and **Home** (Polish Windows, phrase "pogoda", weather), 2026-12-28, build 26300.10251, with network. Method: change made with version 4.0.9, a screenshot of the search results before the change, right after applying, after restarting File Explorer and after signing in again. Result, the same on both: web results disappear right after applying and don't come back in the later steps.
- **US region** (Home, English Windows), 2026-11-16. Method: screenshots of the search results before and after the write. Result: `IsGlobalWebSearchProviderToggleEnabled` = 0 changes nothing, also after a restart. After `BingSearchEnabled` = 0 the web results disappear right away and don't come back after a restart. Same result for `BingSearchEnabled` in the PL region (Home, Polish Windows).
- **Home** and **Pro** (same result), Polish Windows, 2026-10-21. Method: screenshots of the search results (Win+S) for the phrase "pogoda" (weather) after a registry write and restarting File Explorer and SearchHost. Result: the "Microsoft Bing sugestie internetowe" (Microsoft Bing web suggestions) section and the "Microsoft Bing" card disappear; after undo the section comes back.
