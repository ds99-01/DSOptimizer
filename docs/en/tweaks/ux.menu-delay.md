<!-- source: docs/tweaks/ux.menu-delay.md sha256: d8ffdaf1df09c7c8919214603a75e49001e7572bb548722038a7d55bfb48e161 -->

# ux.menu-delay – Open submenus faster

## Verdict for 26H2
Port: the `MenuShowDelay` value exists on a fresh 26H2 as `REG_SZ "400"` (VM), so the tweak has a real, readable state. The effect was measured on 2026-12-28 on Pro and Home: after signing in again a submenu opens after about 0.03 s instead of about 0.4 s (section "Observed effect").

## What it changes
- `HKCU\Control Panel\Desktop`, value `MenuShowDelay`, type **String** (REG_SZ, text with a number of milliseconds), `400` -> `10`.
- Scope `scope=user`: the catalog writes to the hive of the signed-in interactive user, not to the HKCU of the Administrator account.
- The effect comes only after you sign out and sign in again: Windows reads this value at sign-in, and restarting File Explorer changes nothing. In the catalog the item has `effectAfter: signIn`.

The target value `"10"` comes from the previous version (`ux_menu`). The MS documentation (TechNet archive) describes the value only as "milliseconds in decimal notation", default 400, **without giving the lower and upper limits of the range**. So the MS source doesn't confirm that `10` is the "right" value; it's a deliberate choice (practically instant submenus, but non-zero, because the value 0 is sometimes described as a cause of submenus opening by accident – hint). WinUtil (hint) uses 200. Changing the value means changing one field in `ux.json`.

## Sources
- https://learn.microsoft.com/en-us/previous-versions/windows/it-pro/windows-2000-server/cc978617(v=technet.10) – MS archive, accessed 2026-10-17: type REG_SZ, range "milliseconds in decimal", default 400, description of the value.
- https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow – MS, accessed 2026-10-17 (only a summary from a search): `SPI_GETMENUSHOWDELAY`/`SPI_SETMENUSHOWDELAY`, value in ms. The catalog doesn't use this API.
- https://raw.githubusercontent.com/ChristitusTech/winutil/main/config/tweaks.json – hint (WinUtil: 200, String, original 400), accessed 2026-10-17.
- Reading from 26H2 Home and Pro VMs, 2026-10-18.
- Test on 26H2 Pro and Home VMs, 2026-12-28 (build 26300.10251): submenu opening time right after the change, after restarting File Explorer and after signing in again.

## Defaults on a fresh 26H2
Reading from the DSO-26H2-Home and DSO-26H2-Pro VMs (build 26300.9457), 2026-10-18, account `dso`:
- `HKU\<SID>\Control Panel\Desktop\MenuShowDelay` = **REG_SZ `"400"`** (Home and Pro identical).

Not settled (not tested): the system's behavior after the value is deleted.

## Detection and undo
- Detection: the `MenuShowDelay` value (String) equal to `"10"` = `Applied`; `"400"` or a missing value = `NotApplied`.
- Undo: restores the value from the snapshot saved at apply (type String). When there is no snapshot, the `original` fallback = `"400"` (confirmed on the VM).

## Risks and warnings
- `risk=safe`.
- Warning in the catalog: "Submenus open faster after you sign in again; restarting File Explorer isn't enough." Basis: the VM measurement (section "Observed effect").
- Some Win32 applications may ignore the value (hint).

## VM test
VM run of 2026-11-05 (build 26300.9457) on Windows 11 26H2 in English and Polish: `DSO-EN-Home` and `DSO-PL-Home` (Core), `DSO-EN-Pro` and `DSO-PL-Pro` (Professional), **Passed** on each: case `ux-menu-delay`. Full run on each VM: 861 passed, 0 failed, 25 skipped. Earlier runs on Polish Windows below.

VM run of 2026-10-18 (build 26300.9457), DSO-26H2-Home (Core) and DSO-26H2-Pro (Professional), both **Passed**. Local reports, kept outside the repository; in the `main` run VM tests passed 140, 0 failed, 10 skipped (Home and Pro identical).

Case `ux-menu-delay` (`Flow=Full`, `main` run), Home and Pro:
- Checked: `detect-before` = `NotApplied` (Setup set `MenuShowDelay` = `"250"`, unlike the `original` `"400"`), `apply` code 0, `detect-after-apply` = `Applied`, `undo` code 0, `detect-after-undo` = `NotApplied`. `SnapshotBefore` contains `HKU\<SID>\Control Panel\Desktop\MenuShowDelay` String `"250"`, and `SnapshotDiff` (before vs. after undo) is empty, so undo restored the value from the snapshot, not from the `"400"` fallback. Snapshot after apply = `"10"`. `NotWrittenToDiff` empty: apply didn't touch the `HKCU` of the Administrator account.
- Check: none (registry item). There was no restart (not required in the catalog).
- In this run the opening time of menus was not checked (the case checks only the write, detection and undo of the value); the time was measured separately, below.

## Observed effect
- **Pro** (`DSO-EN-Pro`) and **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251. Method: the delay value read from the system (`SystemParametersInfo`) and the time a submenu takes to open after pointing at it, in the `dso` session, before the change and after each step. Result, the same on both: before the change, after applying and after restarting File Explorer the system still reports 400 ms, and the measured submenu opened after 412–429 ms; after signing out and signing in again the system reports 10 ms, and the submenu opens after 32 ms.
- Not checked: which programs ignore this setting.
