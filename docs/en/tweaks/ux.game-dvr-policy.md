<!-- source: docs/tweaks/ux.game-dvr-policy.md sha256: c5ea44d64832c18e797de4d234783f5cd5f5f51807baee1a8f8d171ca835cf4b -->

# ux.game-dvr-policy – Block game recording and broadcasting on the whole computer

## Verdict for 26H2
In the program as a setting, risk: caution, with two notes. The mechanism is documented by MS (Policy CSP / ADMX), but the documentation talks about enforcement on Windows 10 and doesn't list the Home edition, so its effectiveness on 26H2 is unconfirmed.

## What it changes
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR`, value `AllowGameDVR`, **DWord**, set to `0` (Not allowed); `scope=machine`. Microsoft calls these policies "Windows Game Recording and Broadcasting".
- On a fresh 26H2 neither the value nor the `GameDVR` key exists. Apply creates the key; undo deletes the value **and** the empty `GameDVR` key created by apply (the engine mechanism for `registry[]`), and the parent key `...\Policies\Microsoft\Windows` stays.

**Change from the previous version:** `ux_gamedvr` was a per-user switch (HKCU keys). That name now points to this item, that is, a machine policy for all users. The per-user equivalent (`GameDVR_Enabled`) isn't in the program (see `ux.game-dvr.md`: no MS source).

## Sources
- https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-applicationmanagement – MS, accessed 2026-10-17 (page with updated_at 2026-02-28), section AllowGameDVR: type `int`, 0 = Not allowed, 1 = Allowed (default); GP mapping: `Software\Policies\Microsoft\Windows\GameDVR`, value `AllowGameDVR`, file GameDVR.admx; editions: Pro, Enterprise, Education, IoT Enterprise (Home not listed); MS note "The policy is only enforced in Windows 10 for desktop".
- Reading from 26H2 Home and Pro VMs, 2026-10-18 (default state: key and value missing).

## Defaults on a fresh 26H2
Reading from the Home and Pro VMs (build 26300.9457), 2026-10-18:
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR\AllowGameDVR`: **none** – not even the `GameDVR` key exists (Home and Pro). Missing value = "Not Configured" = allowed (CSP: default value 1).

## Detection and undo
- Detection: `AllowGameDVR` = 0 -> `Applied`; missing value or another value -> `NotApplied`. We don't infer "off" from a missing key.
- Undo: restores the previous value; if there was none, it deletes the value (`original` = `<RemoveEntry>`) and the empty `GameDVR` key created by apply.

## Risks and warnings
- `risk=caution`: a machine policy, applies to all users, requires administrator rights.
- No warnings in the catalog. Notes in the catalog: "The block may not work on Windows 11 or on the Home edition." and "Settings may show a message that some settings are managed by your organization." The item's summary says that the effect isn't confirmed.
- **Not tested** whether the policy is enforced on 26H2 Home/Pro; the VM test checks the write, detection and a clean undo, not a change in system behavior.
- It turns off recording and broadcasting; it doesn't remove Game Bar.
- The gain in games wasn't measured.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-18, the same on Home and Pro: before the change `NotApplied`, after apply `Applied` (`AllowGameDVR` = DWORD 0), after undo `NotApplied`. Undo deleted the key `...\Policies\Microsoft\Windows\GameDVR` and left `...\Policies\Microsoft\Windows`.
- Second test, with `AllowGameDVR` = 1 set before the change: undo restored 1 instead of deleting the value.
- **Not checked:** whether the policy is enforced on 26H2 Home/Pro (Game Bar, recording, the "managed by your organization" message); the test checks only the write, detection and a clean undo.
