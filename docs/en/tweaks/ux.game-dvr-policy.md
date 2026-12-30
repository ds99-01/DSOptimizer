<!-- source: docs/tweaks/ux.game-dvr-policy.md sha256: f81fe5454a70fd5694cde3f33d05814c6a2f4002c39f41dd08de9020d0725f20 -->

# ux.game-dvr-policy – Block game recording and broadcasting on the whole computer (no longer in the program)

## Verdict for 26H2
Not in the program since the release after 4.0.9. Microsoft says the policy is only enforced on Windows 10, the program requires Windows 11, and the effect on 26H2 isn't confirmed. You can undo the change from versions 4.0.0–4.0.9 in Change history or with the `DSOptimizer.exe --undo ux.game-dvr-policy --out <file.json>` command; the program must be run as administrator.

## What it changes
In versions 4.0.0–4.0.9:
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR`, value `AllowGameDVR`, **DWord**, set to `0` (Not allowed); `scope=machine`. Microsoft calls these policies "Windows Game Recording and Broadcasting".
- On a fresh 26H2 neither the value nor the `GameDVR` key exists. Apply creates the key; undo deletes the value **and** the empty `GameDVR` key created by apply (the engine mechanism for `registry[]`), and the parent key `...\Policies\Microsoft\Windows` stays.

**The old name `ux_gamedvr`:** in the previous version it was a per-user switch (HKCU keys), and in versions 4.0.0–4.0.9 it pointed to this item, that is, a machine policy for all users. It now works only with `--undo` and `--detect`. The per-user equivalent (`GameDVR_Enabled`) isn't in the program (see `ux.game-dvr.md`: no MS source).

## Sources
- https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-applicationmanagement – MS, accessed 2026-10-17 (page with updated_at 2026-02-28), section AllowGameDVR: type `int`, 0 = Not allowed, 1 = Allowed (default); GP mapping: `Software\Policies\Microsoft\Windows\GameDVR`, value `AllowGameDVR`, file GameDVR.admx; editions: Pro, Enterprise, Education, IoT Enterprise (Home not listed); MS note "The policy is only enforced in Windows 10 for desktop".
- Reading from 26H2 Home and Pro VMs, 2026-10-18 (default state: key and value missing).

## Defaults on a fresh 26H2
Reading from the Home and Pro VMs (build 26300.9457), 2026-10-18:
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR\AllowGameDVR`: **none** – not even the `GameDVR` key exists (Home and Pro). Missing value = "Not Configured" = allowed (CSP: default value 1).

## Detection and undo
- Detection: `AllowGameDVR` = 0 -> `Applied`; missing value or another value -> `NotApplied`. We don't infer "off" from a missing key.
- Undo: restores the previous value; if there was none, it deletes the value (`original` = `<RemoveEntry>`) and the empty `GameDVR` key created by apply.
- Without a history entry, `--undo` deletes the `AllowGameDVR` value even if someone else set it.
- Without the program: in Registry Editor, delete the `AllowGameDVR` value from the `HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR` key. If there was a different value before the change, enter it again.

## Risks and warnings
- `risk=caution`: a machine policy, applies to all users, requires administrator rights.
- **Not tested** whether the policy is enforced on 26H2 Home/Pro; the VM test checks the write, detection and a clean undo, not a change in system behavior.
- It turns off recording and broadcasting; it doesn't remove Game Bar.
- The gain in games wasn't measured.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-18, the same on Home and Pro: before the change `NotApplied`, after apply `Applied` (`AllowGameDVR` = DWORD 0), after undo `NotApplied`. Undo deleted the key `...\Policies\Microsoft\Windows\GameDVR` and left `...\Policies\Microsoft\Windows`.
- Second test, with `AllowGameDVR` = 1 set before the change: undo restored 1 instead of deleting the value.
- Undo after the item was removed from the program, 2026-12-30, build 26300.9457, English Pro and Polish Home, change applied with version 4.0.9: "Undo" in Change history, in a program that no longer has this item, deleted `AllowGameDVR` and the `GameDVR` key and left `...\Policies\Microsoft\Windows`. `--undo ux_gamedvr` restored the value 1 set before the change. `--apply` refused (code 3) and changed nothing, and version 4.0.9 could still undo the change.
- **Not checked:** whether the policy is enforced on 26H2 Home/Pro (Game Bar, recording, the "managed by your organization" message); the test checks only the write, detection and a clean undo.
