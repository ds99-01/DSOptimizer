<!-- source: docs/tweaks/privacy.feedback-notifications.md sha256: 4eecc8273f63a1325eba5a3a393ac9b063fe4c5fcaaa1bf8d23c0b1ad187eef8 -->

# privacy.feedback-notifications – Turn off feedback notifications

## Verdict for 26H2
In the program as a setting, risk: safe. A test on a 26H2 VM (Home and Pro) showed a change in the state of the "Diagnostics & feedback" page in Settings (a banner, the "Feedback frequency" list disappears). The feedback notifications themselves weren't observed.

## What it changes
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection`, value `DoNotShowFeedbackNotifications`, **DWord**, set to `1`; `scope=machine`.
- The `DataCollection` key **exists on a fresh installation**; undo deletes only the value, the key stays (the VM test checks this, condition `KeyPresentAfterUndo`).
- Shared key with `privacy.diagnostic-data-required`; the items are independent.

## Sources
- Microsoft documentation: the `Experience/DoNotShowFeedbackNotifications` policy (Windows 10 1607+; "users will no longer see feedback notifications through the Windows Feedback app"), Group Policy "Do not show feedback notifications", registry from "Manage connections…": `HKLM\Software\Policies\Microsoft\Windows\DataCollection\DoNotShowFeedbackNotifications` = 1.
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (Polish Windows), 2026-10-21: the `DataCollection` key exists, `DoNotShowFeedbackNotifications` **no value** (the "Częstotliwość opinii" (Feedback frequency) list visible).

## Detection and undo
- Detection: `DoNotShowFeedbackNotifications` = DWORD 1 -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting the value, the key stays); `original` = `<RemoveEntry>` is only a fallback.

## Risks and warnings
- `risk=safe`, `suggested=true`.
- No warnings in the catalog. Organization notice in the program (`organizationNotice` = `settings`): "Settings will show a notice that some settings are managed by your organization." Evidence: page state in Settings; the notifications themselves weren't observed.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply. The `DataCollection` key stayed after undo, and the `DoNotShowFeedbackNotifications` value doesn't exist after undo.

## Observed effect
- **Home** (Polish Windows), 2026-10-21. Method: UI Automation of Settings (Diagnostics & feedback) and screenshots after a write through the registry API. Result: the "zarządza organizacja" (managed by your organization) banner, the "Częstotliwość opinii" (Feedback frequency) list disappears from the page; the notifications themselves weren't observed. After undo the list comes back and the banner disappears.
- **Pro** (Polish Windows), 2026-10-21. Same method and same result.
