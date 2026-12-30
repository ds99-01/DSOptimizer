<!-- source: docs/tweaks/privacy.lockscreen-spotlight.md sha256: 7401a80f9e0516b304f7a8d8f2172ecefb3c38fb593d242eba6b871fdb36ea6b -->

# privacy.lockscreen-spotlight – Turn off Windows spotlight on the lock screen

## Verdict for 26H2
In the program as a setting, risk: caution. It is not one of the suggested items. Writing one value switches the "Personalize your lock screen" list from "Windows spotlight" to "Picture"; a test on a 26H2 VM (Home and Pro) confirmed the state of the list, and undo brought back "Windows spotlight". The lock screen picture itself wasn't observed.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager` (in the engine `HKU\<SID of the signed-in user>`), value `SubscribedContent-338387Enabled`, **DWord**, set to `0`; `scope=user`.
- The effect is visible in a newly opened Settings window, without restarting File Explorer and without signing in again.
- The second value from the same sources, `RotatingLockScreenOverlayEnabled` = 0, isn't included: written alone, it changed nothing on Home or Pro (the list before the write, after the write and after undo = Windows spotlight). On a clean VM its value is 1.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-11-07 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET) and observation of the lock screen page in Settings (UI Automation, screenshots).
- Win11Debloat: https://github.com/Raphire/Win11Debloat (branch master), file `Config/Features.json`, lines 487–492 (`DisableLockscreenTips`), and `Regfiles/Disable_Lockscreen_Tips.reg`, lines 2–5; accessed 2026-11-06.
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (English Windows), 2026-11-07: the `ContentDeliveryManager` key exists, `SubscribedContent-338387Enabled` **none** (list = Windows spotlight); `RotatingLockScreenOverlayEnabled` = 1 (the item doesn't change this value).

## Detection and undo
- Detection: `SubscribedContent-338387Enabled` = DWORD 0 -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it); `original` from the catalog (`<RemoveEntry>`) is only a fallback. After undo the list went back to "Windows spotlight".
- The `ContentDeliveryManager` key existed before apply and stays.

## Risks and warnings
- `risk=caution`, `suggested=false`: the lock screen loses Windows spotlight (the list switches to "Picture").
- Warning in the catalog: "Turns off Windows spotlight on the lock screen – instead of pictures of the day, you get a regular picture."
- Relation to `privacy.spotlight` (desktop background): that item's policy (`DisableWindowsSpotlightFeatures` = 1) didn't change the "Personalize your lock screen" list on Home or Pro, even after a VM restart. The two items write different values and act on different places: this one on the lock screen, the other one on the desktop background.
- The "Get fun facts, tips, tricks, and more on your lock screen" checkbox appears after the write, turned off; its Polish label wasn't read.

## VM test
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** on Home (English Windows) and Pro (English and Polish Windows). The test detected the state before the change (`NotApplied`), applied the item (`Applied`), undid it and detected `NotApplied` again. This tests the write and undo; the effect is described in "Observed effect".

## Observed effect
- **Home** (English Windows), 2026-11-07. Method: the `ms-settings:lockscreen` page in a newly opened Settings window (UI Automation, screenshots) before writing `SubscribedContent-338387Enabled` alone, after the write and after undo. Result: before the write the "Personalize your lock screen" list ("Personalizuj ekran blokady" in Polish Windows) = "Windows spotlight" ("W centrum uwagi Windows"), no "fun facts" checkbox; after the write the list = "Picture", and "Choose a photo", "Browse photos" and the "Get fun facts…" checkbox (off) appear; after undo "Windows spotlight" again, no "fun facts" checkbox. Writing both values at once gave the same result.
- **Pro** (English Windows), 2026-11-07. Same method and same result.
- Windows on the VM isn't activated, so all controls on the page were greyed out: this is a reading of the list state, not a click.
- Not checked: a change of the lock screen picture itself. The preview on the page was the same before and after the write (the default Windows picture), and the lock screen wasn't invoked. On activated Windows the page may look different. The Polish label of the "Picture" option wasn't read.
