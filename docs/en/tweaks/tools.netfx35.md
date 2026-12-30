<!-- source: docs/tweaks/tools.netfx35.md sha256: ce1bb9178b86d077fba745d56f6f0cebbc81c4f4d4a09f79f14e1768dd886c43 -->

# tools.netfx35 – Turn on .NET Framework 3.5

## Verdict for 26H2
Port as `kind=action`, `risk=safe` ("Tools" category, a long action with a progress window). On a fresh 26H2 the `NetFx3` component is off and its files aren't on the disk. After it's turned on with DISM, a program for .NET 3.5 compiles and runs (measured on Home).

## What it changes
C# handler `netfx35` (`NetFx35Handler`), without a script:
1. The `ServicingGuard` guard: a running `dism`, `sfc` or `cleanmgr` process = `Refused` "The previous servicing operation is still in progress – try again in a moment.", nothing starts.
2. Step 1 of 2 "Checking the component": `%SystemRoot%\System32\dism.exe /Online /English /Get-FeatureInfo /FeatureName:NetFx3`, limit 5 min. The state comes from the `State : …` line, and `/English` fixes its text regardless of the Windows language.
3. Step 2 of 2 "Downloading and turning on": `%SystemRoot%\System32\dism.exe /Online /English /Enable-Feature /FeatureName:NetFx3 /All /NoRestart`, limit = `timeoutSeconds` = 2,700 s. Windows downloads the files from Windows Update. The percentage from the DISM bar goes to the progress window.
4. After code 0 or 3010 the state is read again with the same command as in step 1, and with the `Enabled` state without a restart also `HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP\v3.5`, `Install` (DWord 1).

DISM runs through `IServicingToolRunner`: outside the Job Object, never killed, without "Stop".

Result after reading the state before turning on:

| State | Result |
|---|---|
| `Enabled` and `Install` = 1 in the registry | `Executed`, ".NET Framework 3.5 is already on – nothing was changed." |
| `Enabled`, but no `Install` = 1 in the registry | `NotConfirmed`, the same message as after turning on |
| `Enable Pending` | `Executed` with a restart, nothing is turned on |
| `Disable Pending` | `Failed`, the computer has to be restarted first |
| `Disabled`, `Disabled with Payload Removed` | turning on |
| DISM doesn't know the component (`0x800F080C`) | `NotSupported` |
| any other code, no `State` line or an unknown state | `Failed` with the code and the log path, nothing is turned on |
| time limit | `NotConfirmed`, nothing is turned on |

Result of turning on:

| Run | Result |
|---|---|
| code 0, the second read shows `Enabled`, and `Install` = 1 | `Executed`, ".NET Framework 3.5 is on." |
| code 3010 and the second read shows `Enabled`, or the second read shows `Enable Pending` | `Executed` with a restart |
| code 0 or 3010, but the component is still off | `Failed` |
| code 0 or 3010, but the state can't be read | `NotConfirmed` |
| `Enabled`, but no `Install` = 1 in the registry | `NotConfirmed` |
| `0x80240438`, `0x8024402C`, `0x800F081F`, `0x800F0906` | `Failed`, "Not done – Windows couldn't download the component. Check the internet connection and try again." |
| `0x800F0907` | `Failed`, "Not done – this computer's policies don't allow downloading the component from Windows Update. Ask the administrator." |
| `0x800F0954` | `Failed`, a message about the company's update server |
| any other code | `Failed` with the code in hexadecimal and the path `%SystemRoot%\Logs\DISM\dism.log` |
| time limit | `NotConfirmed`; DISM keeps working, nothing else starts |

The program doesn't change Windows Update policies here, even when a company server blocks the download.

## Sources
- Test on a 26H2 Home VM (build 26300.9457, en-US), 2026-12-27/28: state, exit codes, time, registry and a test program; samples of the DISM output in `tests/DSOptimizer.Tests.Unit/Repair/Samples/netfx35-*.txt`.
- .NET Framework 3.5 in Windows 11: https://learn.microsoft.com/en-us/dotnet/framework/install/dotnet-35-windows-11 and https://learn.microsoft.com/en-us/dotnet/framework/install/dotnet-35-windows-11-faq (accessed 2026-12-27, MS Learn). Windows 11 26H2 (build 26300) has this component; measured on Home. Only Windows from build 28000 on (26H1) doesn't have it, there is only a standalone installer there.
- The "Windows Features" window and the component name: https://learn.microsoft.com/en-us/dotnet/framework/install/dotnet-35-windows (accessed 2026-12-28, MS Learn).
- Codes `0x800F0906`, `0x800F081F`, `0x800F0907`: https://learn.microsoft.com/en-us/troubleshoot/windows-client/application-management/dotnet-framework-35-installation-error (KB 2734782, accessed 2026-12-28, MS Learn). There, `0x800F0907` means a policy that forbids downloading from Windows Update.
- Code `0x8024402C` (`WU_E_PT_WINHTTP_NAME_NOT_RESOLVED`: the proxy server or target server name can't be resolved): https://learn.microsoft.com/en-us/windows/deployment/update/windows-update-error-reference (accessed 2026-12-30, MS Learn).
- Code `0x800F080C` ("A Windows feature name was not recognized", an example for SNMP): https://learn.microsoft.com/en-us/troubleshoot/windows-client/networking/cannot-install-snmp-wmisnmpprovider (accessed 2026-12-28, MS Learn).
- Features on demand and WSUS: https://learn.microsoft.com/en-us/windows/deployment/update/fod-and-lang-packs (accessed 2026-12-27, MS Learn). Since 22H2 the features are available from WSUS, and since 24H2 the policy no longer has the option to download them directly from Windows Update. This page doesn't list the code `0x800F0954`.

## Defaults on a fresh 26H2
Home, 2026-12-27: `NetFx3` = `Disabled with Payload Removed`; under `HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP` only `CDF`, `v4` and `v4.0`, no `NDP\v3.5` key. Pro: not measured.

## Detection and undo
Not applicable: `kind=action` without detection and undo. The effect is confirmed by reading the component state and the `Install` value again; without that the result is `NotConfirmed`, never "Done". The component is turned off by hand in the "Windows Features" window.

## Risks and warnings
- `risk=safe`: turns on a Windows component whose files Windows downloads itself; doesn't change other settings.
- Warnings in the catalog: "Needs internet: Windows downloads the component from Windows Update. It usually takes a few minutes, sometimes over ten." and "No undo in the program – turn the component off in the "Windows Features" window."
- After the time limit DISM keeps working in the background, and the next long repair gets `Refused`.
- Not measured: code 3010 and the `Enable Pending` / `Disable Pending` states, `0x800F0954` on a computer with WSUS, `0x800F080C` on a Windows without this component, and `0x800F081F`, `0x800F0906` and `0x800F0907`.

## VM test
Case `tools-netfx35-offline` in `tests/vm/cases.psd1`: `Flow='Execute'`, a VM without a network, expected `Failed`, code 1 and the message about the internet; `Check`: the component is still off, no `NDP\v3.5` key, `dism.exe` isn't running. The whole action with a network, run through the program (4.0.9 preview, 2026-12-28, build 26300.10251), passed on Pro (en-US) and Home (pl-PL).

## Observed effect
Method: the same DISM commands run from an administrator account on a clean VM, then compiling and running a small program for .NET 3.5.
- **Home** (`DSO-EN-Home`, 26300.9457), 2026-12-27/28: turning on ended with code 0 after 517 s and 372 s (two runs from a clean VM), state `Enabled`, `Install` = 1, `Version` = `3.5.30729.4926`, no restart required. Before turning on there was no compiler `%SystemRoot%\Microsoft.NET\Framework64\v3.5\csc.exe` and no `v2.0.50727\mscorwks.dll`. Afterwards the compiler built the test program (code 0), and the program printed `CLR=2.0.50727.9179` (code 0).
- Home without a network: `0x80240438` after 11 s, state unchanged.
- Without a network on 2026-12-30, English Windows, Home and Pro (build 26300.9457) and Pro (build 26300.10251): `0x8024402C`. What decides which of the two codes DISM returns was not established.
- **Home** (`DSO-PL-Home`, 26300.10251), 2026-12-28, through the program: the first run turned the component on, the second returned ".NET Framework 3.5 is already on – nothing was changed."
- **Pro** (`DSO-EN-Pro`, 26300.10251), 2026-12-28, through the program: the same check passed. DISM run directly and the test program weren't measured on Pro.
