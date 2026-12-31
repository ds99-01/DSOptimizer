<p align="center">
  <img src="docs/images/dsoptimizer-privacy-en.png" alt="DSOptimizer window: the Privacy and AI page, with the state of each item and a description of the selected one" width="860">
</p>

<h1 align="center">DSOptimizer</h1>

<p align="center">
Free, open-source cleanup for a fresh Windows 11.<br>
Remove preinstalled apps, turn off ads, telemetry and AI features, and see the state of every setting before you change it.
</p>

<div align="center">

**2027 edition.** Tested on Windows 11 26H2.

</div>

<p align="center">
  <a href="https://github.com/ds99-01/DSOptimizer/releases/latest"><b>Download</b></a> &nbsp;·&nbsp;
  <a href="https://dsoptimizer.com/">Website</a> &nbsp;·&nbsp;
  <a href="https://dsoptimizer.com/docs/">Every item explained</a> &nbsp;·&nbsp;
  <a href="README.pl.md">Polski</a>
</p>

<p align="center">
  <a href="https://github.com/ds99-01/DSOptimizer/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/ds99-01/DSOptimizer?label=release"></a>
  <a href="LICENSE"><img alt="License: MPL 2.0" src="https://img.shields.io/badge/license-MPL%202.0-blue"></a>
</p>

## How it works

1. **It reads first.** Items already set on this computer are marked "Applied". Nothing is selected and nothing changes yet.
2. **You choose.** Select items or click "Select suggested". Each item says what it changes and warns you where a change can do harm.
3. **It applies and records.** Before applying settings it tries to create a restore point. Changes to settings and startup apps go to the Change history, where you can undo them. App removals, repairs and a few one-time actions cannot be undone, and the program says so before you run them.

Besides privacy and AI settings, the program removes preinstalled apps, installs popular programs through winget, manages startup apps and runs common repairs, such as Windows Update reset and system file repair. The full list is in [the details](docs/readme/details.md#whats-inside).

## Proof, not promises

| Claim | How to check it |
|---|---|
| No telemetry, no self-updates | [Network measurement, version 4.0.9](docs/zrodla/2026-12-28-v4-0-9-pomiar-sieci.md) (in Polish): with the window open, the only connection is the version check on `api.github.com`; with it turned off, none |
| The file you downloaded is the one that was built | `SHA256SUMS.txt` in every release |
| Microsoft Defender does not flag it | VirusTotal, version 4.0.9: [`DSOptimizer.exe`](https://www.virustotal.com/gui/file/a77a058bbd96f7da8e51969d7774fa70908b2a49bbdba3cdbf280d22108dd2b8) 0/70, [zip](https://www.virustotal.com/gui/file/eeeb15df20c45f2588e4b093864b3e21446acd59500a61d9be9d7b613ce2054d) 0/67, [installer](https://www.virustotal.com/gui/file/6486323c28bf60c6153bdd1e866bd43729b249ab30116b5f21a0544dbe2e3265) 4/70 (Arctic Wolf, DeepInstinct, SecureAge, Skyhigh; not Microsoft Defender). On a VM: [antivirus report, version 4.0.1](docs/zrodla/2026-10-30-v4-0-1-raport-antywirus.md) (in Polish), Defender with current signatures and cloud protection blocked none of 18 checked steps (Windows 11 Pro, zip) |
| You can read and build the code | This repository, MPL 2.0: `dotnet build DSOptimizer.sln -c Release` |
| It leaves Defender, UAC and SmartScreen alone | [Security page](https://dsoptimizer.com/security/) |

## Download

| File | What it is |
|---|---|
| `DSOptimizer-<version>.zip` | Portable: unpack and run, also from a USB drive |
| `DSOptimizer-<version>-setup.exe` | Installer into Program Files, with Start menu and desktop shortcuts |

Windows 11 x64 and an administrator account. Tested on Windows 11 26H2 Home and Pro, in English and Polish.
Compare the file with `SHA256SUMS.txt` from the same release: `Get-FileHash .\DSOptimizer-<version>.zip`.

> [!NOTE]
> The files are not digitally signed yet, so the first time Windows shows "Windows protected your PC".
> Check the checksum, then click "More info" and "Run anyway".

## More

- [Details](docs/readme/details.md): language, requirements, download and installer, privacy, what can and cannot be undone
- [Command-line mode](docs/readme/cli.md): commands, exit codes, JSON report, building from source
- [Every item explained](https://dsoptimizer.com/docs/): what it changes, risk, technical details
- [Contributing](CONTRIBUTING.md) and [security policy](SECURITY.md): reporting bugs and vulnerabilities, rules for catalog items

## License

Mozilla Public License 2.0, see [LICENSE](LICENSE). The DSOptimizer name and the DŚO mark are not covered by the license; modified versions must use a different name. App icons are not covered by this repository's MPL 2.0 license; the rights to them belong to their owners.
Third-party libraries and fonts: [THIRD_PARTY_NOTICES_EN.md](THIRD_PARTY_NOTICES_EN.md).

Made by Dawid Świeboda ([github.com/ds99-01](https://github.com/ds99-01)). Questions: [contact@dsoptimizer.com](mailto:contact@dsoptimizer.com) · Security: [security@dsoptimizer.com](mailto:security@dsoptimizer.com) · Support: [GitHub Sponsors](https://github.com/sponsors/ds99-01) or [buycoffee.to](https://buycoffee.to/dsoptimizer), voluntary, unlocks nothing.
