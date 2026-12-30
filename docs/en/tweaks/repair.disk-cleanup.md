<!-- source: docs/tweaks/repair.disk-cleanup.md sha256: e58c18aa0ae89984492d7ea119cd6d3885c5f25e320c5e5058a9c391080dd30f -->

# repair.disk-cleanup – Clean up the disk

## Verdict for 26H2
In the program as an action, risk: safe ("Repairs" category, a long repair with a progress window). A fixed set of steps, with the way each one is done chosen by measurement on 26H2 Home and Pro VMs: direct deletion for files, a cmdlet for Delivery Optimization, DISM for the component store. **No `cleanmgr`**: on the Home and Pro VMs "Temporary Files" started outside the user session didn't finish within the 1,200 s limit, freed about 18 MB net and deleted only the 10-day-old file, not the 2-day-old one. The gain from Delivery Optimization on the VM was small (files being downloaded at that moment stay); a large gain after finished downloads is **to be confirmed on hardware**.

## What it changes
1. When a `dism`, `sfc` or `cleanmgr` process is already running, the program refuses (`Refused`): "The previous servicing operation is still in progress – try again in a moment." Nothing starts. Then it reads the free space of the system drive.
2. Step 1 of 6 "System temporary files": deletes files older than 24 h and empty old subfolders from `%SystemRoot%\Temp`. A file opened by any program stays as "in use". Links (junctions, symbolic links) are deleted as the link only, their target stays untouched. The folder itself stays. Missing folder = skipped.
3. Step 2 of 6 "Account temporary files": the same in `<profile>\AppData\Local\Temp` of the signed-in account. The profile comes from the `ProfileImagePath` value of the key `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\<SID>`. The step is skipped with a note when it isn't known who is signed in (the program doesn't clean its own account instead), or when the profile path is missing or isn't a full local path.
4. Step 3 of 6 "Delivery Optimization": `Delete-DeliveryOptimizationCache -Force`; command missing = skipped, command error = step error. The program doesn't read the cache size afterwards, and the only evidence is that there was no error, so the result says "done – the command finished without errors (files that are downloading right now are kept)", not "cleared". After the 20 min limit the command is interrupted and the step ends with an error; together with the DISM limit in step 5, the worst case is about 40 min of waiting.
5. Step 4 of 6 "Downloaded updates": no `%SystemRoot%\SoftwareDistribution\Download` = skipped without touching the services. Otherwise the program stops the running `wuauserv` and `bits`, deletes the whole content of the folder except files in use, and restores the services with a reading of their state. A service didn't stop = step skipped, the services return to their previous state. A service didn't come back = step error and an entry in "Not restored".
6. Step 5 of 6 "Component store": `%SystemRoot%\System32\dism.exe /Online /Cleanup-Image /StartComponentCleanup` **without** `/ResetBase`, wait limit 20 min. Code 0 = done, 3010 = done with a restart (**not measured**), any other = error with the code and `%SystemRoot%\Logs\DISM\dism.log`. After the limit: "still running in the background after 20 min – the program stopped waiting, and DISM keeps working", overall result `NotConfirmed`. Success is judged by the exit code, **not** by the `Number of Reclaimable Packages` line from `/AnalyzeComponentStore`, because on the VM it stayed after a cleanup too.
7. Step 6 of 6 "Account thumbnails": `thumbcache_*.db` files in `<profile>\AppData\Local\Microsoft\Windows\Explorer` (no subfolders, no `iconcache_*`); locked ones are skipped and counted. File Explorer creates the thumbnails again. Account condition as in step 2.
8. A result with the amount of freed space, rounded down. When the free space dropped: "the freed space can't be reported accurately (other programs were writing to the disk)". Below it, one line per step: "done" with the number of files, "skipped" or "error" with the reason.

Result: `Executed` when no step has an error and nothing was left running in the background; a step error = `Failed` with the list (the other steps run anyway); DISM after the limit or "Stop" between steps = `NotConfirmed`. Skips don't spoil the result.

Doesn't touch: the Recycle Bin, the Downloads folder, restore points, memory dumps (`*.dmp`, `Minidump`), Windows.old (a separate item).

## Sources
- Test on 26H2 Home and Pro VMs (build 26300.9457, pl-PL), 2026-10-22: cleanup of temporary files, Delivery Optimization, downloaded updates, the component store and account thumbnails.
- `/StartComponentCleanup` and `/ResetBase` (after `/ResetBase`, installed updates can't be uninstalled): https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/clean-up-the-winsxs-folder (accessed 2026-10-23, MS Learn).
- `Delete-DeliveryOptimizationCache`: https://learn.microsoft.com/en-us/powershell/module/deliveryoptimization/delete-deliveryoptimizationcache (accessed 2026-10-23, MS Learn; the cmdlet page has empty descriptions, including for `-Force` – the effect comes from a VM measurement).
- `ProfileList\<SID>\ProfileImagePath`: value read on the VM, no separate MS page for this value – evidence: VM test.

## Defaults on a fresh 26H2
`SoftwareDistribution\Download` doesn't exist (step 4 skipped), the Delivery Optimization cache is empty without a network, account thumbnails: 15 files (2 × 1 MB + small ones) – reading 2026-10-22. The component store's "Cache and Temporary Data" of 481 MB (Home) / 404 MB (Pro) was read after earlier DISM runs in the same measurement, not on a clean VM (see "Observed effect").

## Detection and undo
Not applicable: `kind=action` without detection and undo. The effect is shown by the file counters (deleted, too recent, in use), the DISM exit code, the state of the services after the restore and the free space before/after. Deleted files can't be restored (they're temporary files and caches that Windows recreates).

## Risks and warnings
- `risk=safe`: temporary files only if older than 24 h, but downloaded updates and caches in full (whatever their age), and components replaced by newer ones; doesn't change settings.
- Time: usually under 1 min on a VM (DISM about 12 s); the wait limit for DISM is 20 min, after it DISM keeps working in the background.
- "Stop" works only between steps.
- During step 4 the `wuauserv` and `bits` services are stopped; an update being downloaded at that moment may download again (not measured).
- No `/ResetBase`, so none of the effect MS describes for `/ResetBase` ("All existing update packages can't be uninstalled after this command is completed"); according to MS, `/StartComponentCleanup` alone removes the previous versions of updated components right away, without the 30-day grace period of the Task Scheduler task.
- Known limitation: between checking a subfolder and reading its content there's a narrow window; a swap in that window gives at most inflated counters, and deletions outside the folder being cleaned are blocked by the final-path check of each element.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro, no network: 2026-10-23 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. Two cases: `repair-disk-cleanup` (program on the signed-in user's account) and `repair-disk-cleanup-admin` (program on a different administrator account; the account steps then apply to the signed-in user, not to the program's account).
- Details from 2026-10-23, Home and Pro: `Executed`. An independent reading confirmed that the 2-day-old files, the old subfolder, the files in `Download` and the test thumbnail were gone. The fresh files, the `iconcache_*` file and the file in the folder behind the link stayed; the link was deleted as the link only. The services that were running before the test kept running, and `dism.exe` was no longer running.
- Time: the first run 20–54 s (DISM 17 s), the second one, with the store already cleaned, 3–9 s.
- In all runs of 2026-10-23 the program wrote that the freed space can't be reported accurately: the free space on C: dropped by 1–120 MB during the run (the VM right after starting, test files of a few KB each).

## Observed effect
Method: a separate measurement of each step on a VM: a prepared set of files, the free space on C: and folder sizes before and after, `/AnalyzeComponentStore` before and after.
- **Home** (build 26300.9457), 2026-10-22: the old temporary files deleted, a fresh one and an open one stay, the link deleted as a link, the file in its target untouched. `Delete-DeliveryOptimizationCache -Force` with a cache of 5.16 GB / 4 jobs: 0.3 s, folder −28.6 MB, jobs in progress stay. `SoftwareDistribution\Download`: 255 MB / 8 files deleted with `wuauserv` and `bits` stopped. `StartComponentCleanup`: code 0 in 12.1 s, +449 MB ("Cache and Temporary Data" 481 MB → 0). Thumbnails: 15 files deleted with `explorer.exe` running.
- **Pro** (build 26300.9457), 2026-10-22: the same; Delivery Optimization 5.43 GB / 7 jobs → folder −28.6 MB; `StartComponentCleanup` code 0 in 11.7 s, +367 MB (404 MB → 0).
- Component store on a clean VM (program test, 2026-10-23): `StartComponentCleanup` didn't free any measurable space. The 449 and 367 MB were measured after earlier `DISM /RestoreHealth` and `/ScanHealth` runs – they probably created the "Cache and Temporary Data" (**not measured**). How much space it frees on a computer in use: **to be confirmed on hardware**.
- A large gain from Delivery Optimization after finished downloads: **to be confirmed on hardware** (on the VM, Windows Update was downloading during the measurement).
