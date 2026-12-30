<!-- source: docs/tweaks/privacy.settings-365-ads.md sha256: aba8aed131dccc4cedbad9b98a9eac6211501bcec65c2c2938a258c55bbfbe18 -->

# privacy.settings-365-ads – Microsoft account cards on the Settings home page (DisableConsumerAccountStateContent)

## Verdict for 26H2
Not in the program: no observed effect on Home and Pro. The Microsoft account cards on the Settings home page stayed after the policy was written and after a VM restart. The Enterprise and Education editions, for which Microsoft lists this policy, weren't checked. The "Back up your PC to Microsoft account" card after a VM restart wasn't checked either, because in the trial with a restart it didn't appear in any phase.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered:
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent`, `DisableConsumerAccountStateContent`, DWord, `1`.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-11-07 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET) and observation of the Settings home page (UI Automation, screenshots), also with a VM restart.
- Microsoft Learn, Policy CSP Experience: https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-experience (ms.date 2026-10-14, accessed 2026-11-07): the policy is listed only for the Enterprise and Education editions.
- Win11Debloat: https://github.com/Raphire/Win11Debloat (branch master), files `Config/Features.json`, lines 744–748, and `Regfiles/Disable_Settings_365_Ads.reg`, lines 2–3 (UTF-16 file; line numbers after conversion to UTF-8, without blank lines); accessed 2026-11-06.
- RemoveWindowsAI: https://github.com/zoicware/RemoveWindowsAI (branch main), file `RemoveWindowsAi.ps1`, line 1125; accessed 2026-11-06.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (English Windows), 2026-11-07: the `HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent` key and the `DisableConsumerAccountStateContent` value: **none**.

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
**Home** and **Pro** (same result), English Windows, 2026-11-07. Result: **no effect**.
- Without a restart, with network: the Settings home page (`ms-settings:` in a new window) before writing the policy, after writing it and after undo. The "Back up your PC to Microsoft account" and "It’s all here with Microsoft account" cards are there every time.
- With a VM restart after the write and after undo, no network: the "It’s all here with Microsoft account" card is there in all phases. The "Back up your PC to Microsoft account" card wasn't there in any, so there is no result for it after a restart.
