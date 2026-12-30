<!-- source: docs/tweaks/privacy.edge-diagnostic-data.md sha256: caacf1cf36553b94bec46f9d0d9d7aaddce450b825dffa9e12b447b5afc84e8b -->

# privacy.edge-diagnostic-data – Turn off diagnostic data and feedback in Edge

## Verdict for 26H2
In the program as a setting, risk: caution. It is not one of the suggested items. Three Edge policies; a test on a 26H2 VM (Home and Pro) showed an effect in Edge settings: the required diagnostic data setting off and locked (`DiagnosticData`) and the feedback setting locked (`UserFeedbackAllowed`, separate observation), both with a notice that your organization manages them. `PersonalizationReportingEnabled` had no separate observation; what it does is described on Microsoft's page. Not suggested, because `DiagnosticData` = 0 also turns off Edge's required diagnostic data, which Microsoft doesn't recommend, and Edge shows the settings as managed by your organization.

## What it changes
- `HKLM\SOFTWARE\Policies\Microsoft\Edge`, three **DWord** values set to `0`: `DiagnosticData`, `PersonalizationReportingEnabled`, `UserFeedbackAllowed`; `scope=machine`.
- `UserFeedbackAllowed` is an optional entry from the sources; it's included because a separate observation showed an effect.
- On a fresh 26H2 there's no `Edge` key (the `HKLM\SOFTWARE\Policies\Microsoft` key exists). Apply creates the key; "Detection and undo" describes what happens to it on undo.
- No Windows restart. In the test Edge was started again in every phase; Microsoft's pages for the `DiagnosticData` and `UserFeedbackAllowed` policies say "Requires browser restart", so an open Edge window may not show the change until the browser restarts.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-11-07 (build 26300.9457, Windows not activated, local account, with network): write through the registry API (.NET) and observation in Edge (UI Automation, screenshots), plus reading the `edge://policy` table.
- Microsoft Edge policy pages (MS Learn, accessed 2026-11-07; all of them: path `SOFTWARE\Policies\Microsoft\Edge`, `REG_DWORD`, not marked as deprecated, not limited to domain-joined or MDM-managed computers):
  - policy index: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies (ms.date 2026-11-04);
  - `DiagnosticData`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/diagnosticdata (ms.date 2026-05-20): type Integer, "Off (0) = Off (Not recommended)", "'Off' turns off required and optional diagnostic data collection. This option isn't recommended.", "Requires browser restart";
  - `PersonalizationReportingEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/personalizationreportingenabled (ms.date 2026-05-20): title (accessed 2026-11-08) "Allow personalization of ads, Microsoft Edge, search, news and other Microsoft services by sending browsing history, favorites and collections, usage and other browsing data to Microsoft", "If you disable this policy, users can't change or override the setting.", "This setting isn't available for child accounts or enterprise accounts.";
  - `UserFeedbackAllowed`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/userfeedbackallowed (ms.date 2026-09-11): "If you disable this policy, users can't invoke Edge Feedback.", "Requires browser restart".
- Win11Debloat: https://github.com/Raphire/Win11Debloat (branch master), files `Regfiles/Disable_Telemetry.reg` lines 35–39 and `Regfiles/Disable_Edge_Ads_And_Suggestions.reg` lines 2–16 (`UserFeedbackAllowed`); accessed 2026-11-06.
- privacy.sexy: https://github.com/undergroundwires/privacy.sexy (branch master), file `src/application/collections/windows.yaml`, lines 9301–9330 and 10280–10317; accessed 2026-11-06.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (English Windows), 2026-11-07: the `HKLM\SOFTWARE\Policies\Microsoft` key exists, the `HKLM\SOFTWARE\Policies\Microsoft\Edge` key and all three values: **none** (in Edge settings "Required diagnostic data" as text without a toggle, "Send optional diagnostic data…" off and inactive, "Feedback" off and active). The "Feedback" state was read only on Home; on Pro the page didn't load in time.

## Detection and undo
- Detection: all values from "What it changes" equal to the written ones -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it) and deletes the `Edge` key if apply created it and it's empty; when it holds values of another Edge item, the key stays and the program reports this with a warning. `original` from the catalog (`<RemoveEntry>`) is only a fallback.
- The `HKLM\SOFTWARE\Policies\Microsoft` key existed before apply and stays.
- The `Edge` key is shared with other Edge items (for example `privacy.edge-shopping-recommendations`); when it existed before apply with another item's values, undo keeps the key and those values. The VM test of `privacy.edge-newtab-content` checks the same mechanism.

## Risks and warnings
- `risk=caution`, `suggested=false`: `DiagnosticData` = 0 also turns off Edge's required diagnostic data ("'Off' turns off required and optional diagnostic data collection"), and Microsoft doesn't recommend it ("Off (Not recommended)"). The value `0` stays, because the sources write it and the test showed an effect with it.
- Warning in the catalog: "It also turns off required data, which Microsoft doesn't recommend." Organization notice in the program (`organizationNotice` = `edge`): "Edge treats these settings as managed by your organization and won't let you change them."
- The Polish wording of the Edge settings and of the organization notice wasn't read, so the program's Polish texts describe them without a quote; in English: "Required diagnostic data", "Send optional diagnostic data to improve Microsoft products", "Feedback", "This setting is managed by your organization".

## VM test
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** on Home (English Windows) and Pro (English and Polish Windows). The test detected the state before the change (`NotApplied`), applied the item (`Applied`), undid it and detected `NotApplied` again. This tests the write and undo; the effect is described in "Observed effect".

## Observed effect
Edge started again in every phase with the `--no-first-run` flag (without it the welcome screen covered the page). The `edge://settings/?search=…` pages and the `edge://policy` table were read (UI Automation, screenshots) before the write, after the write and after undo.
- **Home** (English Windows), 2026-11-07, Edge 157.0.4341.42.
  - `DiagnosticData` and `PersonalizationReportingEnabled` written together. Before the write "Required diagnostic data" as text without a toggle, "Send optional diagnostic data…" off and inactive; after the write a "Required diagnostic data" toggle appears, off, inactive, with "This setting is managed by your organization", and "Send optional diagnostic data…" gets the same text; after undo as before the write. In `edge://policy`: `DiagnosticData` `0`, `PersonalizationReportingEnabled` `false`; both Platform, Device, Mandatory, status OK.
  - `UserFeedbackAllowed` separately. Before the write "Feedback" off and active; after the write off, inactive, with "This setting is managed by your organization."; after undo off and active. The setting is off already on a clean VM, so the effect is that it gets locked. In `edge://policy`: `false`, Platform, Device, Mandatory, status OK.
- **Pro** (English Windows), 2026-11-07.
  - `DiagnosticData` and `PersonalizationReportingEnabled` (Edge 152.0.4191.66 before the write, 157.0.4341.42 after the write and after undo): same result as on Home, also in `edge://policy`.
  - `UserFeedbackAllowed` (Edge 157.0.4341.42): after the write and after undo the same result as on Home, also in `edge://policy`. The before-write phase wasn't read on Pro (the page didn't load in time).
- `PersonalizationReportingEnabled` had no separate observation: the "personalization" search returned only "Manage your history, privacy and personalization settings." in all phases, and the "Allow Microsoft to save your browsing activity… to personalize…" setting was already off on the clean VM and didn't change.
- The `edge://settings/privacy` page didn't show these settings, because in Edge 157 it is only a list of subpages.
- Not checked: the sending of diagnostic data from Edge itself (network traffic), or the value `1` ("RequiredData") of the `DiagnosticData` policy.
