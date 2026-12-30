<!-- source: docs/tweaks/privacy.edge-copilot.md sha256: 677cd1866e534014421cf6fb00f0e78267c7a7ab0db95fd004e15e1172c4ce7e -->

# privacy.edge-copilot – Hide the Copilot button in Edge

## Verdict for 26H2
In the program as a setting, risk: caution. It is not one of the suggested items. Six Edge policies written together; a test on a 26H2 VM (Home and Pro) showed that the "Chat" / "Czat" (Copilot) button disappears from the Edge toolbar. Which of the six policies does it wasn't separated; the others had no separate observation, and Microsoft's pages describe what they do. Not suggested, because Edge treats these settings as policies managed by your organization.

## What it changes
- `HKLM\SOFTWARE\Policies\Microsoft\Edge`, six **DWord** values set to `0`: `CopilotPageContext`, `EdgeEntraCopilotPageContext`, `Microsoft365CopilotChatIconEnabled`, `NewTabPageBingChatEnabled`, `EdgeHistoryAISearchEnabled`, `ComposeInlineEnabled`; `scope=machine`.
- `HubsSidebarEnabled` (in the sources together with these policies) isn't included: when it's disabled, Edge never shows the sidebar ("If you disable this policy, the Sidebar is never shown."), and without it the effect was the same (the "Chat" button disappears). So the item doesn't hide the Edge sidebar.
- On a fresh 26H2 there's no `Edge` key (the `HKLM\SOFTWARE\Policies\Microsoft` key exists). Apply creates the key; "Detection and undo" describes what happens to it on undo.
- No Windows restart. In the test Edge was started again in every phase; whether an already open Edge window shows the change right away wasn't checked.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-11-07 (build 26300.9457, Windows not activated, local account, with network): write through the registry API (.NET) and observation of the Edge toolbar and the `edge://newtab` page (UI Automation, screenshots), plus reading the `edge://policy` table.
- Microsoft Edge policy pages (MS Learn, accessed 2026-11-07; all of them: path `SOFTWARE\Policies\Microsoft\Edge`, `REG_DWORD`, not marked as deprecated, not limited to domain-joined or MDM-managed computers):
  - policy index: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies (ms.date 2026-11-04);
  - `CopilotPageContext`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/copilotpagecontext (ms.date 2026-05-20): "This policy applies only to Microsoft Entra ID profiles in Microsoft Edge. It doesn't apply to Microsoft account (MSA) profiles."; accessed 2026-12-30: "Applies to a profile that is signed in with a Microsoft account: No";
  - `EdgeEntraCopilotPageContext`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/edgeentracopilotpagecontext (ms.date 2026-08-18): "applies only to users who are signed in to Microsoft Edge with a Microsoft Entra account"; accessed 2026-12-30: "Applies to a profile that is signed in with a Microsoft account: No";
  - `Microsoft365CopilotChatIconEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/microsoft365copilotchaticonenabled (ms.date 2026-05-20): "For users in an Entra ID Microsoft Edge profile …", "If the policy is disabled: Copilot doesn't appear in the toolbar."; accessed 2026-12-30: "Applies to a profile that is signed in with a Microsoft account: No";
  - `NewTabPageBingChatEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/newtabpagebingchatenabled (ms.date 2026-05-20): the page title refers to the Edge Enterprise new tab page; accessed 2026-12-30: "Applies to a profile that is signed in with a Microsoft account: No";
  - `EdgeHistoryAISearchEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/edgehistoryaisearchenabled (ms.date 2026-05-20): "When disabled, users can only perform exact match (verbatim) searches in their history."; accessed 2026-12-30: "Applies to a profile that is signed in with a Microsoft account: No", "When enabled or not configured, users can search using synonyms, natural language phrases, and minor spelling errors to find previously visited pages.";
  - `ComposeInlineEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/composeinlineenabled (ms.date 2026-05-20): "This policy applies only to Microsoft Entra accounts and doesn't apply to Microsoft accounts."; accessed 2026-12-30: "Applies to a profile that is signed in with a Microsoft account: No", "Commercial Writing features powered by Microsoft 365 Copilot Chat require a Microsoft Entra account and aren't available with personal Microsoft accounts.";
  - `HubsSidebarEnabled` (policy outside the item): https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/hubssidebarenabled (ms.date 2026-05-20, accessed 2026-11-08): "If you disable this policy, the Sidebar is never shown.", "As of Microsoft Edge version 141, the Microsoft365CopilotChatIconEnabled policy is the only means of controlling the display of Copilot in the toolbar.".
- Win11Debloat: https://github.com/Raphire/Win11Debloat (branch master), files `Config/Features.json` lines 770–774 and `Regfiles/Disable_Edge_AI_Features.reg` lines 2–11; accessed 2026-11-06.
- RemoveWindowsAI: https://github.com/zoicware/RemoveWindowsAI (branch main), file `RemoveWindowsAi.ps1`, lines 958–977; accessed 2026-11-06.
- privacy.sexy: https://github.com/undergroundwires/privacy.sexy (branch master), file `src/application/collections/windows.yaml`, lines 9945–10088; accessed 2026-11-06.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (English Windows), 2026-11-07: the `HKLM\SOFTWARE\Policies\Microsoft` key exists, the `HKLM\SOFTWARE\Policies\Microsoft\Edge` key and all six values: **none** (the "Chat" button on the Edge toolbar).

## Detection and undo
- Detection: all values from "What it changes" equal to the written ones -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it) and deletes the `Edge` key if apply created it and it's empty; when it holds values of another Edge item, the key stays and the program reports this with a warning. `original` from the catalog (`<RemoveEntry>`) is only a fallback.
- The `HKLM\SOFTWARE\Policies\Microsoft` key existed before apply and stays.
- The `Edge` key is shared with other Edge items (for example `privacy.edge-shopping-recommendations`); when it existed before apply with another item's values, undo keeps the key and those values. The VM test of `privacy.edge-newtab-content` checks the same mechanism.

## Risks and warnings
- `risk=caution`, `suggested=false`: the "Chat" (Copilot) button disappears from the Edge toolbar.
- No warnings in the catalog. Notes in the catalog: "According to Microsoft, Edge history search then no longer understands synonyms or typos." and "If Edge is signed in with a Microsoft account, the change may not work; this wasn't checked." Organization notice in the program (`organizationNotice` = `edge`): "Edge treats these settings as managed by your organization and won't let you change them."
- The organization notice is based on the `edge://policy` table: all six policies as Platform, Device, Mandatory, status OK. A notice about management by your organization next to the Copilot settings wasn't read; with other Edge policies such a notice appears next to the locked setting (`privacy.edge-shopping-recommendations`).
- According to Microsoft's pages, `CopilotPageContext`, `EdgeEntraCopilotPageContext` and `ComposeInlineEnabled` apply only to Edge profiles signed in with a Microsoft Entra account, and `Microsoft365CopilotChatIconEnabled` describes users in an Entra ID profile. The Edge profile on the VM was local, not signed in, and the "Chat" button disappeared anyway.
- Wording: the "Chat" / "Czat" button, the "Copilot menu" / "Menu Copilot" button (read in English and in Polish).

## VM test
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** on Home (English Windows) and Pro (English and Polish Windows). The test detected the state before the change (`NotApplied`), applied the item (`Applied`), undid it and detected `NotApplied` again. This tests the write and undo; the effect is described in "Observed effect".

## Observed effect
Edge started again in every phase with the `--no-first-run` flag (without it the welcome screen covered the page); Edge 157.0.4341.42 in all phases. The toolbar, the `edge://newtab` page and the `edge://policy` table were read (UI Automation, screenshots) before the write, after the write and after undo.
- **Home** (English Windows), 2026-11-07. Six policies, that is, the item's variant: the "Chat" button was there before the write, disappeared after the write and came back after undo. In `edge://policy` each of the six policies: `false`, Platform, Device, Mandatory, status OK.
- **Pro** (English Windows), 2026-11-07. Same method and same result.
- The variant with seven policies, with `HubsSidebarEnabled`, gave the same effect on the "Chat" button on Home and Pro.
- The "Copilot menu" button appeared in Edge 157 also in phases without the policies, so "Chat" is what shows the effect. The policies were written together; which of them does it wasn't separated. According to the `HubsSidebarEnabled` page, `Microsoft365CopilotChatIconEnabled` controls the display of Copilot in the toolbar; the other five policies had no separate observation; Bing Chat elements on the new tab page weren't recognized either before or after the write.
- Not checked: an Edge profile signed in with a Microsoft account or Microsoft Entra, a notice about management by your organization next to the Copilot settings, Edge versions other than 157.0.4341.42.
