<!-- source: docs/tweaks/sec.take-ownership-menu.md sha256: 1d68ca918ba16f4f42b3904c71c5e177b2a0504de6c5fd624d3c8405396fbf33 -->

# sec.take-ownership-menu – Add "Take ownership" to the context menu

## Verdict for 26H2
In the program as a setting, risk: caution. The mechanism (static verbs in `HKLM\SOFTWARE\Classes`, a submenu with `ExtendedSubCommandsKey`, `Extended`, `AppliesTo`) is described by MS, and **the specific structure that works on 26H2 was settled by the VMs and the manual test with UAC** (below). The item only adds menu entries; it doesn't take ownership of anything itself. Everything in `registry[]` (C# API), no script, no `reg.exe`, no top-level `runas` key.

## What it changes
Under each of the two shell classes: `*` (files) and `Directory` (folders). All REG_SZ, paths in `HKLM\SOFTWARE\Classes\<Class>\shell\DSOptimizer.TakeOwnership` (not `HKCR\`, because `HKCR` is the merged view of `HKLM\Software\Classes` and `HKCU\Software\Classes`, and the tweak has `scope=machine`):

| Key | Value | Data |
|---|---|---|
| `...\DSOptimizer.TakeOwnership` | `MUIVerb` | `Take ownership` (in Polish: `Przejmij na własność`) |
| `...\DSOptimizer.TakeOwnership` | `Extended` | empty REG_SZ (entry only with Shift) |
| `...\DSOptimizer.TakeOwnership` (only `Directory`) | `AppliesTo` | `NOT (System.ItemPathDisplay:="C:\Windows" OR System.ItemPathDisplay:~<"C:\Windows\" OR System.ItemPathDisplay:="C:\")` |
| `...\DSOptimizer.TakeOwnership` | `ExtendedSubCommandsKey` | `<Class>\shell\DSOptimizer.TakeOwnership\ExtendedSubCommandsKey` (path relative to HKCR, for example `*\shell\DSOptimizer.TakeOwnership\ExtendedSubCommandsKey`) |
| `...\ExtendedSubCommandsKey\Shell\runas` | `MUIVerb` | `Take ownership (administrator)` (in Polish: `Przejmij na własność (administrator)`) |
| `...\ExtendedSubCommandsKey\Shell\runas` | `HasLUAShield` | empty REG_SZ (UAC shield, visual only) |
| `...\ExtendedSubCommandsKey\Shell\runas\command` | (default) | file (`*`): `cmd.exe /c takeown /f "%1" /a && icacls "%1" /grant *S-1-5-32-544:F /c /l /q` |
| | | folder (`Directory`): `cmd.exe /c takeown /f "%1" /a /r /d Y && icacls "%1" /grant *S-1-5-32-544:F /t /c /l /q` |

- The Administrators group always by SID `S-1-5-32-544` (`*S-1-5-32-544`, the asterisk marks a SID in `icacls`), never by name (on Polish Windows the group is called "Administratorzy").
- `runas` appears **only** in the submenu of our own key; the top-level `shell\runas` is neither created nor touched.
- `AppliesTo` is **only on `Directory`**. It isn't on `*`, because excluding files under `C:\Windows` wasn't tested on the VM (see the warnings).
- The menu name (`MUIVerb`) is in the program language at the time you apply the item: in Polish `Przejmij na własność` and `Przejmij na własność (administrator)`, in English `Take ownership` and `Take ownership (administrator)` (the `localized` field of these 4 registry entries; the text comes from the catalog translation table). Written through the registry API (Unicode), without `reg.exe` and without argv.
- What the command does: `takeown /a` gives ownership to the Administrators group (not the current user), `icacls /grant *S-1-5-32-544:F` adds full control for that group; folders: `/r /d Y` and `/t` cover the whole tree, `/c` continues after errors, `/l` works on the link rather than its target, `/q` suppresses messages.

## Sources
- MS Learn, "Creating Shortcut Menu Handlers" (ms.date 2018-05-31, page updated 2025-07-03; accessed 2026-10-18): https://learn.microsoft.com/en-us/windows/win32/shell/context-menu-handlers
  - static verb `<ProgID>\shell\<verb>` with a `command` subkey; `Extended` (REG_SZ without data, verb only with Shift); `MUIVerb`; `HasLUAShield`; `AppliesTo` (AQS, only "fast properties"); cascading menus from the registry.
  - **Inconsistency in the MS source:** step 3 of the cascading menu description says "add an `ExtendedSubCommandsKey` subkey" (the subkey alone), while the introduction talks about reusing verb sets by "specifying the same `ExtendedSubCommandsKey`" (a value pointing to a path). **The VM settled it** (manual test, below): the `ExtendedSubCommandsKey` value **plus** the subkey works, and the subkey alone (literal step 3) doesn't create a submenu.
  - MS doesn't claim that the `runas` verb in a submenu elevates privileges; that's the result of the VM test.
- MS Learn, `ShellExecuteW`, verb `runas`: "Launches an application as Administrator. User Account Control (UAC) will prompt the user for consent": https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shellexecutew
- MS Learn, "Merged View of HKEY_CLASSES_ROOT": https://learn.microsoft.com/en-us/windows/win32/sysinfo/merged-view-of-hkey-classes-root
- MS Learn, `takeown` (ms.date 2025-11-04): `/a` – ownership for the Administrators group; `/r`; `/d {Y|N}` only with `/r`: "Y – … The directory permissions are replaced with permission granting the user full control only": https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/takeown
- MS Learn, `icacls` (ms.date 2025-06-06): numeric SID with an asterisk; `/grant`, `/t`, `/c`, `/l`, `/q`: https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/icacls
- MS Learn, Advanced Query Syntax and `System.ItemPathDisplay` (for `AppliesTo`): https://learn.microsoft.com/en-us/windows/win32/search/-search-3x-advancedquerysyntax, https://learn.microsoft.com/en-us/windows/win32/properties/props-system-itempathdisplay

### VM results (Home and Pro, build 26300.9457, Polish Windows)
- **(3) Collisions (2026-10-18):** in `HKLM\SOFTWARE\Classes\{*,Directory,Drive,Folder,AllFileSystemObjects}\shell` there's no `runas` or `DSOptimizer.TakeOwnership` (Home and Pro).
- **(4a) Visibility (2026-10-18):** `Shell.Application` `Verbs()` doesn't show an entry with `Extended` and doesn't expand submenus, so **the visibility and operation of the submenu can't be checked this way; a manual test in Explorer settled them.** The root `C:\`: registration under `*` and `Directory` does **not** give an entry on `C:\` (it appears only with `Drive` or `Folder`).
- **(4b) `AppliesTo` (2026-10-18, `Directory` only):** variants with just `NOT ...:="C:\Windows"` exclude only `C:\Windows` itself. The chosen variant (the one in the table above) excluded `C:\Windows`, `System32`, `C:\Windows\Temp` and `C:\`, and kept the test folder. Limitations: the path `C:\Windows` is fixed, text comparison; the result applies to folders, files under `C:\Windows` weren't filtered.
- **(5) Recursion (2026-10-18, Home and Pro):** `takeown /f <folder> /a /r /d Y` on Polish 26H2 ends with code 0, without a prompt, and covers the folder, a file, a subfolder without list permission (`Deny ListDirectory`) and the file in it. `icacls /setowner ... /t /c /l` left the file in such a subfolder with its previous owner (code 0, but "Access is denied"), so `takeown` was chosen for recursion.
- **(6) Special names (2026-10-18):** spaces, Polish letters, `&`, `^`, `!`: code 0, owner `S-1-5-32-544` and explicit full control for Administrators on the target (file, or folder and its child), with nothing else changed. Names with `%` (also mixed): **code 1, nothing changes** (`takeown`: "File or Directory not found"; mechanism: `cmd.exe` expands `%...%` even inside quotes – an inference, not a reading).
- **Manual UAC test (VM Pro, 2026-10-18/19):**
  - **Subkey alone** `ExtendedSubCommandsKey\Shell\runas` (literally MS step 3): Explorer showed the entry **without a submenu arrow**; clicking it gave a message that no app is associated with this file, and nothing changed, the owner included. **Not usable.**
  - **`ExtendedSubCommandsKey` value + subkey** with `Extended`, **without `AppliesTo`** and with test labels: submenu arrow visible, after choosing the entry a UAC prompt, after approval the owner is `S-1-5-32-544` on the file, the folder, the file in the folder, the subfolder without list permission and the file in it. Explicit `(A;;FA;;;BA)` on the file, the folder and the file in the folder; the subfolder without list permission has the ACL `PAI(A;OI;FA;;;BA)(A;CI;FA;;;BA)` (see the "ACL replacement" item below), and the file in it `(A;;FA;;;BA)(A;ID;FA;;;BA)`. **This structure is the basis for the catalog entry.**
  - **Scope of confirmations:** the `AppliesTo` exclusion was checked separately, in measurement (4b) through `Verbs()`, without `Extended`. The exact combination the program writes (value + subkey + `Extended` + `AppliesTo` on `Directory` + Polish labels) was checked with a click on the real catalog item on 2026-10-19, only on Pro (section "VM test").

## Defaults on a fresh 26H2
Read from the Home and Pro VMs (2026-10-18): none of the keys `...\shell\DSOptimizer.TakeOwnership` (or `...\shell\runas`) exists, so the `original` of each value = `<RemoveEntry>` (none). The keys `HKLM\SOFTWARE\Classes\*\shell` and `...\Directory\shell` exist on both VMs (see (3)).

## Detection and undo
- Detection: all values from `registry[]` equal to the target ones -> `Applied`; none -> `NotApplied`; some -> `Partial`. This is honest, because the item promises only menu entries; whether the menu actually shows and whether the command works isn't detected (it depends on Explorer and UAC).
- The menu name (`MUIVerb`) is written in the program language at the time you apply the item, and detection accepts both versions (Polish and English, type REG_SZ, exact text): a menu applied in Polish stays `Applied` after you switch the program to English, and the other way around. Different text or a different value type = mismatch. Undo removes the entries as before (it restores the snapshot, regardless of the language).
- Undo from the journal restores the snapshot (no value = deletion). Undo deletes **empty keys created by Apply** (from the deepest: `command`, `runas`, `Shell`, `ExtendedSubCommandsKey`, `DSOptimizer.TakeOwnership`), never below 2 segments under the hive. The keys `*\shell` and `Directory\shell` existed before and stay.
- **Undo doesn't touch other keys:** an existing `*\shell\runas` (or another verb) before apply is the same after undo (unit test on a registry stand-in). If someone added a value to our key, the key stays, and undo reports the warning "Key … remained after undo (it isn't empty)".
- Undo **doesn't undo** ownership or permission changes made from the menu: it only removes the menu entry.
- The aliases `sec_take_ownership` and `sec_take_ownership_remove` point to the same item; "remove" in the previous version = undo of this item.

## Risks and warnings
- `risk=caution`. Warnings in the catalog: "Using the entry removes the file's protection. On system files and in WindowsApps it can break updates and apps." and "Other accounts, including the system, can lose access to the files. Undo doesn't restore owners or permissions." Note in the catalog: "Used on a folder, it covers everything inside and takes a long time if the folder is large."
- Risk details:
  - Changing the ownership of system files can break updates and Windows Resource Protection; the TrustedInstaller state can't be restored easily.
  - Undo removes only the menu and **doesn't undo** ownership or permission changes.
  - **ACL replacement:** on a folder that an administrator can't list, `takeown /r /d Y` **replaces the whole ACL** (VM: after the command, the SDDL of a subfolder without list permission is `O:BAG:S-1-5-21-…-513D:PAI(A;OI;FA;;;BA)(A;CI;FA;;;BA)`: Administrators only, inheritance off; SYSTEM and Users lost access). Taking over such folders, for example `C:\Program Files\WindowsApps`, can break apps.
  - Recursion on a large tree takes a long time.
  - The entry is visible only with Shift in the classic menu ("Show more options") and requires UAC approval.
  - **The path `C:\Windows` is hard-coded** in the exclusion (`AppliesTo`): Windows on a different drive letter isn't excluded. The exclusion works only for folders; **files in `C:\Windows` aren't excluded** (manual test on Pro, 2026-10-19: the entry is there on a file; not checked on Home).
  - **The `%` character:** names containing `%` end with an error (code 1) and change nothing, because `cmd.exe` expands `%...%`. Spaces, Polish letters and `& ^ !` work.
  - The drive root (`C:\`) doesn't get the entry, because the entries are under `*` and `Directory`, not under `Drive` (VM, (4a)).
- No promises of security or performance.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): the registry structure **Passed** on each version. Operation from the menu: manual test only.
- Details from 2026-10-19 (build 26300.9457), Home and Pro: the program wrote all the values (`Applied`), undo deleted both `DSOptimizer.TakeOwnership` keys, an existing `*\shell\runas` that isn't ours stayed untouched, and the final state was the same as before the change. The test reads only the registry.
- Program in English, 2026-10-29 (Polish Windows, Home and Pro) and 2026-11-05: **Passed**. The names written are `Take ownership` (`*` and `Directory`) and `Take ownership (administrator)`; undo deleted both keys.
- Automatic test of operation from the menu: **Skipped** on each version, because it requires a Shift-click in the classic Explorer menu and UAC consent.
- Manual test on the Pro VM after applying the item with the program, 2026-10-19: a file outside `C:\Windows` and a folder: the submenu and the UAC prompt appear. The folders `C:\Windows` and `C:\Windows\System32`: no entry, as the `AppliesTo` exclusion intends. A file in `C:\Windows`: the entry is there (known limitation: the exclusion applies only to folders).
- **Not checked:** `takeown /d Y` on Windows in a language other than Polish, names with `%` in the menu, or recursion on large trees; the finished item was clicked only on Pro and only up to the UAC prompt.
