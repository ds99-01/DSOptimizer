<!-- source: docs/tweaks/tools.winutil.md sha256: 6992f4f6244a8990243a7643562778208e0654b7d5ff2cafc2b174f6d20b324b -->

# tools.winutil – Open WinUtil (Chris Titus)

## Verdict for 26H2
In the program as an action, risk: caution. The item downloads the official `winutil.ps1` from the latest stable GitHub release, checks its SHA256 and opens it in a separate PowerShell window. It does nothing more; the user doesn't have to look up the command that starts WinUtil. This is someone else's code from the internet, run as administrator, and DSOptimizer doesn't assess its content.

This is the **second exception** to the rule "the program doesn't download anything by itself" (the first: RustDesk from GitHub). Scope: one file (`winutil.ps1`), one repo (`ChrisTitusTech/winutil`), one source (`releases/latest`).

## What it changes
DSOptimizer itself changes nothing in the system apart from the script file in the downloads folder:
1. `GET https://api.github.com/repos/ChrisTitusTech/winutil/releases/latest` (15 s limit).
2. Checking the release: not `prerelease` or `draft`, a tag made of digits (`26.10.07`), exactly one `winutil.ps1` file, at most 5 MB, with a `digest` `sha256:` field (without it = refusal).
3. Checking the address: https, host `github.com`, path exactly `/ChrisTitusTech/winutil/releases/download/<tag>/winutil.ps1`.
4. Download to `%ProgramData%\DSOptimizer\downloads\<guid>.ps1`: redirects only to `release-assets.githubusercontent.com`/`objects.githubusercontent.com` over https, 5 MB and 2 min limits.
5. The SHA256 of the file on disk, computed right before the start, must equal the `digest` from the API (a mismatch = the file is deleted, nothing starts).
6. `powershell.exe -NoExit -NoProfile -ExecutionPolicy RemoteSigned -File "<file>"` in a separate window, with administrator rights inherited from DSOptimizer. DSOptimizer doesn't wait for this window to close.

After every failure the file is deleted. After the start it stays (PowerShell reads it) and is removed at the next download (WinUtil or RustDesk) once it's more than 24 h old; without a next download the file stays. The program log records the tag, path, size and SHA256.

Results: success "Opened the WinUtil <tag> window (file from the GitHub release, SHA256 matches)." Every failure is `Failed` with the reason, e.g. "Not done – no connection to GitHub.", "Not done – GitHub is temporarily refusing requests (rate limit)." or "Not done – the downloaded file failed the check."

What WinUtil changes depends on the release and on what you click in its window; the item doesn't promise it.
We don't use: `-EncodedCommand`, the development branch or the preset variant (`-Preset`). The WinUtil code isn't in the repo.

## Sources
- WinUtil releases on GitHub: https://github.com/ChrisTitusTech/winutil/releases (API `releases/latest`); on the day of the measurement (2026-10-26) tag `26.10.07`, `winutil.ps1` 927,798 B, `digest` field with SHA256, the file has no Authenticode signature (`Get-AuthenticodeSignature` = `NotSigned`), so we don't verify a signature – the SHA256 from the API remains.
- WinUtil README (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/README.md), "Quick Start" section: "WinUtil must be run as Administrator because it performs system-wide changes." The former command from the README (`irm … | iex`) was replaced with the file from the release.
- WinUtil license: MIT, "Copyright (c) 2022 CT Tech Group LLC". We don't copy the code, so there's no entry in `THIRD_PARTY_NOTICES.md`.
- Previous, non-public version: `tool_winutil`; its tip "Avoid the 'Tweaks' tab on LTSC!" has no source, so it wasn't carried over.
- VM measurement (2026-10-26, Home and Pro with a network and current Defender signatures 1.461.204.0). The `winutil.ps1` file from the release (SHA256 = `digest`, `-ExecutionPolicy RemoteSigned -File`) opens the "WinUtil 26.10.07" window with the GUI on both editions, zero Defender detections. The former `irm … | iex` wasn't blocked under these conditions either; the change stays, because it removes a pattern caught by scanners and gives an honest message without a network.

## Defaults on a fresh 26H2
Not applicable: the item doesn't read or write settings. The system state after running it is the PowerShell window process and the `<guid>.ps1` file in `%ProgramData%\DSOptimizer\downloads` (the folder doesn't exist on a clean VM; it's created at the first download).

## Detection and undo
Not applicable: `kind=action` without detection and undo. `Executed` means the file passed the check and the PowerShell process started; DSOptimizer doesn't check or undo the effect of WinUtil.

## Risks and warnings
- Warnings in the catalog (the gist of the first: you run someone else's code from the internet as administrator): "You run someone else's code from the internet as administrator – DSOptimizer doesn't check what the script contains." and "DSOptimizer doesn't track or undo changes made in the WinUtil window."
- Note in the catalog: "Needs internet: it downloads the latest release from GitHub every time."
- DSOptimizer doesn't check the content – SHA256 only confirms that the file matches the GitHub release, not that the code is safe; every new release may work differently.
- Requires a network connection; without it nothing opens.
- No presets and no development branch. Changes made in the WinUtil window aren't undone by DSOptimizer.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro, no network: 2026-10-26 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Case `tools-winutil-offline`: `Failed` with code 1 and the message "no connection to GitHub"; no PowerShell window opened and no file was left in `downloads`.
- The effect with a network (`tools-winutil-effect`): **Skipped**, because a regular run has no network. Separate test with a network, 2026-10-26, Home and Pro: this item, run from the program's command line, gave `Executed` and opened the "WinUtil 26.10.07" window.
