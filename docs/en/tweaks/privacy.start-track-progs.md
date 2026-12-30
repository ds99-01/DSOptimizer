<!-- source: docs/tweaks/privacy.start-track-progs.md sha256: fd3c3878952deea5059a80bacc269f2d6b032e90f57f7b4978237acc8dc1e661 -->

# privacy.start-track-progs – Turn off improving Start and search results

## Verdict for 26H2
In the program as a setting, risk: caution. The "Improve Start and search results" toggle (the `ms-settings:privacy-general` page) is changed by writing one value; a test on a 26H2 VM (Home and Pro) confirmed the toggle state, and the "Show most used apps" setting (Personalization > Start) becomes inactive. Evidence: toggle state in Settings; the content itself wasn't observed.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` (in the engine `HKU\<SID of the signed-in user>`), value `Start_TrackProgs`, **DWord**, set to `0`; `scope=user`.
- Mechanism of the `SystemSettings_Privacy_StoreAppUsage_ToggleSwitch` toggle from a registry diff on the VM: turning it off writes `Start_TrackProgs` = 0, turning it on writes 1. On a clean VM the value doesn't exist and the toggle is on.
- The toggle in a newly opened Settings window is off right away, without a restart.
- Side effect: after the write the "Show most used apps" setting on Personalization > Start is inactive, so the list of most used apps can't be turned on.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-11-07 (build 26300.9457, Windows not activated, local account, no network): write through the registry API (.NET), a registry diff after switching the toggle both ways and observation in Settings (UI Automation, screenshots).
- Win11Debloat: https://github.com/Raphire/Win11Debloat (branch master), file `Regfiles/Disable_Telemetry.reg`, lines 25–27; accessed 2026-11-06.
- WinUtil: https://github.com/ChrisTitusTech/winutil (branch main), file `config/tweaks.json`, line 543; accessed 2026-11-06.
- privacy.sexy: https://github.com/undergroundwires/privacy.sexy (branch master), file `src/application/collections/windows.yaml`, line 7792; accessed 2026-11-06.
- Microsoft Support, "General privacy settings in Windows", Windows 11: https://support.microsoft.com/en-us/windows/privacy/general-privacy-settings-in-windows (accessed 2026-12-30): "Let Windows improve Start and search results by tracking app launches", "Windows can personalize your Start menu based on the apps that you launch." The page describes the toggle, not the registry value.
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (English Windows), 2026-11-07: the `Explorer\Advanced` key exists, `Start_TrackProgs` **none** (toggle on; "Show most used apps" off but active).

## Detection and undo
- Detection: `Start_TrackProgs` = DWORD 0 -> `Applied`; missing value or a different value (including 1 written by the toggle) -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it, 1 = toggle on); `original` from the catalog (`<RemoveEntry>`) is only a fallback.
- The `Explorer\Advanced` key existed before apply and stays.

## Risks and warnings
- `risk=caution`, `suggested=false`: the item isn't suggested, because it turns off the "Show most used apps" feature. After the write the "Show most used apps" setting is inactive (Home and Pro), so the list of most used apps in Start is no longer available; after undo the setting is active again.
- Warning in the catalog: "In the Start menu settings, "Show most used apps" can no longer be turned on."

## VM test
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** on English Home, English Pro and Polish Pro (apply and undo).

## Observed effect
- **Home** and **Pro** (same result), English Windows, 2026-11-07. Method: the `ms-settings:privacy-general` and `ms-settings:personalization-start` pages in a newly opened Settings window (UI Automation, screenshots), the "Improve Start and search results" toggle ("Popraw wyniki uruchamiania i wyszukiwania" in Polish Windows) and the "Show most used apps" setting ("Pokaż najczęściej używane aplikacje"). Evidence: toggle state in Settings; the content itself wasn't observed. Result:
  - before the write: the toggle on (no value), "Show most used apps" off and active,
  - after the write: the toggle off, "Show most used apps" off and inactive,
  - after undo: the toggle on, "Show most used apps" off and active.
- Undo in the test restored the value 1, because the toggle had been switched both ways once before the item's write. The state "no value = toggle on" is visible in the reading from before the switching.
- Not checked: the results in the Start menu and in search themselves, or the list of most used apps with the setting turned on.
