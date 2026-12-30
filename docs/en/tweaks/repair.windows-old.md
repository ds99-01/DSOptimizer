<!-- source: docs/tweaks/repair.windows-old.md sha256: 2f7c787132cd47317caed258fec3197d1dd74c53b2baa4bcfd62b3dc977d35fa -->

# repair.windows-old – Remove the previous Windows installation

## Verdict for 26H2
In the program as an action, risk: caution ("Repairs" category, a long repair with a progress window). Mechanism measured on 26H2 Home and Pro VMs: the "Previous Installations" handler of Disk Cleanup (`cleanmgr /sagerun`) recognizes a prepared `C:\Windows.old` folder and deletes it. DSOptimizer doesn't take ownership of the files and doesn't change their permissions. The prepared folder is ordinary files owned by `BUILTIN\Administratorzy` (BUILTIN\Administrators on English Windows); a real `Windows.old` after a feature update has files with a `TrustedInstaller` ACL and thousands of items – this scenario is **to be confirmed on hardware**.

## What it changes
1. When a `dism`, `sfc` or `cleanmgr` process is already running, the program refuses (`Refused`): "The previous servicing operation is still in progress – try again in a moment." Nothing starts.
2. No `<SystemDrive>\Windows.old` = `NotSupported` "There's no previous Windows installation – nothing to remove." When the folder can't be checked (access denied, folder being deleted, drive not ready) = `Failed` "Couldn't check folder … – nothing was changed."
3. Before any write, the program checks the `StateFlags7351` value under each subkey of `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches` (64-bit view). An existing value (someone else's `cleanmgr /sageset:7351` or an earlier interrupted run), a read error or a missing `VolumeCaches\Previous Installations` key = `Failed` "… – nothing was changed."
4. Once confirmed, the run can't be stopped: the window doesn't offer "Stop", and the command line has no stop. You can back out only in the confirmation window.
5. Step 1 of 2 "Disk Cleanup": `StateFlags7351` = DWORD `2` (selected) **only** under `VolumeCaches\Previous Installations`, then `%SystemRoot%\System32\cleanmgr.exe /sagerun:7351`, wait limit 45 min. The program waits for the process to end; whether removing the flag before it ends changes the result – not measured. It always removes its own `StateFlags7351` value, also after an error and after the limit. A failed selection = `Failed`, cleanmgr doesn't start. A failed removal = `Failed` with an entry in "Not restored" (otherwise the next run would refuse because of item 3).
6. Step 2 of 2 "Check" (verification):
   - the folder doesn't exist = `Executed` "Removed the previous Windows installation. Freed: …." (a cleanmgr code ≠ 0 is added as a note; MS doesn't document the cleanmgr codes);
   - the folder exists = `Failed` "The Windows.old folder still exists (freed: …).";
   - the folder can't be checked = `NotConfirmed` with a request to check it manually;
   - after the limit = `NotConfirmed` "Cleanup is still running in the background – the program stopped waiting after 45 min." and the folder state; cleanmgr keeps working.

## Sources
- Test on 26H2 Home and Pro VMs (build 26300.9457, pl-PL), 2026-10-22: deletion of a prepared `C:\Windows.old` by cleanmgr, `StateFlags`, times and limits.
- `cleanmgr` (`/sageset:n`, `/sagerun:n`, n = 0–9999): https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/cleanmgr (MS Learn, as cited in the measurement of 2026-10-22).
- `StateFlagsNNNN` under `VolumeCaches\<handler>` (0 = not selected, 2 = selected): https://learn.microsoft.com/en-us/troubleshoot/windows-server/backup-and-storage/automating-disk-cleanup-tool (MS Learn, as cited in the measurement).
- Windows.old and no way back after deletion ("this can't be undone (you won't be able to go back to your previous version of Windows)"; the system itself deletes the previous version 10 days after the update): https://support.microsoft.com/en-us/windows/delete-your-previous-version-of-windows-f8b26680-e083-c710-b757-7567d69dbb74 (Microsoft Support, accessed 2026-10-23).
- Personal files in Windows.old after an upgrade with the "Nothing" option ("If the Nothing option is selected in the Choose what to keep window when upgrading Windows, personal files aren't migrated to the new installation of Windows. However, the personal files are temporarily saved to the Windows.old folder for 10 days."; "Example folders that usually contain user files are Documents, Pictures, and Desktop."): https://support.microsoft.com/en-us/windows/deployment/install-upgrade/retrieve-files-from-the-windows-old-folder-after-a-windows-upgrade (Microsoft Support, accessed 2026-12-30). The page doesn't say anything about an upgrade that keeps files. Resetting the computer doesn't create Windows.old, and after 10 days Windows itself deletes most of the folder's content.

## Defaults on a fresh 26H2
`C:\Windows.old` doesn't exist (the item gives `NotSupported`). `VolumeCaches`: 31 handlers, including `Previous Installations`, no `StateFlags*` value at all – reading 2026-10-22 (Home and Pro).

## Detection and undo
Not applicable: `kind=action` without detection and undo. The effect is confirmed by whether the folder exists after cleanmgr finishes, and by the free space before/after. A deleted previous installation can't be restored.

## Risks and warnings
- Windows.old may contain old documents and pictures (after an upgrade that didn't keep files). The item deletes the whole folder together with `Users`, without asking about files, and they can't be restored afterwards.
- `risk=caution`: after deletion you can't go back to the previous version of Windows (Microsoft Support).
- Warnings in the catalog: "Windows.old may contain your old documents and pictures. Copy them out before removal, or they'll be lost." and "After removal, you can't go back to the previous version of Windows. Can't be stopped once confirmed."
- Note in the catalog: "Disk Cleanup may work for many minutes and show its own window on the desktop."
- Time: the folder disappears within a few seconds; Disk Cleanup finished after 7 s (program tests) or after about 11 min (separate measurement in the user session); with a real, large Windows.old – not measured. Wait limit 45 min, after it cleanmgr keeps working in the background.
- Once confirmed, it can't be stopped: "Stop" is inactive during the whole run.
- The `StateFlags7351` setting exists only for the duration of the run and concerns a single handler; someone else's value with this number = refusal without changes.
- Started outside the user session (session 0), cleanmgr deletes the folder but doesn't finish within 1,200 s; in the user session this problem didn't occur. Running this item from session 0 – not measured; the expected result is `NotConfirmed` after 45 min, with the folder already deleted.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro, no network: 2026-10-23 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- `repair-windows-old-absent` (a fresh VM without `Windows.old`): `NotSupported`, code 1, "nothing to remove"; no `StateFlags7351` value was created, and cleanmgr wasn't running.
- `repair-windows-old` (a prepared ordinary `C:\Windows.old` folder with test files, program on the signed-in user's account): `Executed`; details in "Observed effect".
- **Not checked:** a real `Windows.old` after a feature update, whether the cleanmgr window appears in the user session, and whether Disk Cleanup also removes Windows.old from other drives (according to Microsoft, `/sagerun` runs against all drives: "All drives on the computer are enumerated and the selected profile runs against each drive.", the `cleanmgr` page in "Sources", accessed 2026-12-30).

## Observed effect
Method: a separate measurement of cleanmgr: a prepared 200 MB folder, `StateFlags7351` only under `Previous Installations`, `cleanmgr /sagerun:7351`, a reading every 5 s (folder, free space, processes), after the run a reading of all `VolumeCaches`.
- **Home** (build 26300.9457), 2026-10-22: in the user session the folder disappears in ≤ 5 s, and cleanmgr ends on its own after 641 s with code 0. Outside the user session the folder also disappears in ≤ 5 s and the space comes back (+208.8 MB), but cleanmgr runs until the 1,200 s limit. After each run the flag is absent under all 31 keys.
- **Pro** (build 26300.9457), 2026-10-22: the same; in the user session it ends after 665 s with code 0.
- What `DismHost` does for about 11 min after the folder is deleted – not measured (the free space changes by less than 1 MB during that time).
- Program test, 2026-10-23, Home and Pro: `cleanmgr.exe /sagerun:7351` ends **with code 0 after 7 s**, `Executed` "Removed the previous Windows installation. Freed: 158 MB." (Home) / "… 193 MB." (Pro). Independent reading: the folder doesn't exist, there's no `StateFlags7351` value, cleanmgr isn't running. Second run: again code 0 after 7 s, freed 192 MB / 198 MB, and `DismHost` wasn't working in the background. Why the separate measurement took 641/665 s and the program test 7 s – **not measured**.
- A real `Windows.old` after a feature update (`TrustedInstaller` files, from a few to a dozen or so GB, the go-back option in Settings): **to be confirmed on hardware** – on a VM it can't be honestly recreated without changing ACLs.
