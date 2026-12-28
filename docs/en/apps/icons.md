<!-- source: docs/apps/icons.md sha256: 0eb058663903a0e1f554d6fc2a3ab6fda13068bc464e53e2a2fb8754a5ba5b84 -->

# App icons on the "Install" page

An icon helps you recognize an app in the list right away. The files are in the program (`src/DSOptimizer.App/Assets/AppIcons`,
64×64 PNG), so DSOptimizer downloads nothing for them. Winget search results have no icons: they show the first letter of the name.

App names and icons are trademarks of their owners. They only show which app will be installed; they do not mean any affiliation or
endorsement. At the owner's request an icon will be removed (report it at https://github.com/ds99-01/DSOptimizer/issues).

## Sources

- **installed app**: the icon from the file of an app installed with winget on a test machine, in the version given.
- **Dashboard Icons**: a file from the set https://github.com/homarr-labs/dashboard-icons/tree/a3b1928ca23eb004d33577c7473474aeb0d58bef, license Apache-2.0
  (text: [third-party components](../../../THIRD_PARTY_NOTICES_EN.md)).
- **none**: the program shows the first letter of the name, and for runtime libraries its own library mark.

All .NET versions share one icon.

| Item | Source | App and version, or file in the set |
|---|---|---|
| `install.chrome` | Dashboard Icons | `png/google-chrome.png` |
| `install.firefox` | Dashboard Icons | `png/firefox.png` |
| `install.brave` | Dashboard Icons | `png/brave.png` |
| `install.opera` | Dashboard Icons | `png/opera.png` |
| `install.discord` | Dashboard Icons | `png/discord.png` |
| `install.telegram` | Dashboard Icons | `png/telegram.png` |
| `install.signal` | Dashboard Icons | `png/signal.png` |
| `install.zoom` | Dashboard Icons | `png/zoom.png` |
| `install.thunderbird` | installed app | Mozilla Thunderbird 162.0 |
| `install.vlc` | installed app | VLC media player 3.0.24 |
| `install.k-lite` | installed app | K-Lite Codec Pack Standard 20.3.0 |
| `install.foobar2000` | installed app | foobar2000 2.26.5 |
| `install.obs-studio` | installed app | OBS Studio 33.0.3 |
| `install.audacity` | installed app | Audacity 4.0 |
| `install.handbrake` | installed app | HandBrake 1.12.0 |
| `install.gimp` | installed app | GIMP 3.2.8 |
| `install.paint-net` | installed app | Paint.NET 5.2.1 |
| `install.irfanview` | installed app | IrfanView 4.76 |
| `install.onlyoffice` | installed app | ONLYOFFICE Desktop Editors 10.0.0 |
| `install.libreoffice` | Dashboard Icons | `png/libreoffice.png` |
| `install.openoffice` | installed app | Apache OpenOffice 4.1.17 |
| `install.foxit-reader` | Dashboard Icons | `png/foxit-icon.png` |
| `install.acrobat-reader` | installed app | Adobe Acrobat Reader 26.003.22210 |
| `install.sumatrapdf` | installed app | SumatraPDF 3.6.1 |
| `install.pdf24` | installed app | PDF24 Creator 11.36.1 |
| `install.7zip` | Dashboard Icons | `png/7zip.png` |
| `install.notepadplusplus` | installed app | Notepad++ 8.9.9.1 |
| `install.everything` | installed app | Everything 1.4.1.1032 |
| `install.powertoys` | installed app | PowerToys 0.103.3551.0 |
| `install.winrar` | installed app | WinRAR 7.30 |
| `install.sharex` | installed app | ShareX 22.5.0 |
| `install.qbittorrent` | installed app | qBittorrent 5.3.2 |
| `install.keepassxc` | installed app | KeePassXC 2.8.0 |
| `install.total-commander` | installed app | Total Commander 11.58.1 |
| `install.putty` | installed app | PuTTY 0.85 |
| `install.winscp` | installed app | WinSCP 6.7.2 |
| `install.advanced-ip-scanner` | installed app | Advanced IP Scanner 2.5.1 |
| `install.google-drive` | installed app | Google Drive 135.0.1.0 |
| `install.cpu-z` | installed app | CPU-Z 3.02.1 |
| `install.hwmonitor` | installed app | HWMonitor 1.68 |
| `install.gpu-z` | installed app | GPU-Z 2.72.0 |
| `install.hwinfo` | installed app | HWiNFO 8.70 |
| `install.msi-afterburner` | installed app | MSI Afterburner 4.6.6 |
| `install.crystaldiskinfo` | installed app | CrystalDiskInfo 9.9.6 |
| `install.crystaldiskmark` | installed app | CrystalDiskMark 9.0.4 |
| `install.wiztree` | installed app | WizTree 4.35 |
| `install.windirstat` | installed app | WinDirStat 2.9.3 |
| `install.rustdesk` | Dashboard Icons | `png/rustdesk.png` |
| `install.anydesk` | Dashboard Icons | `png/anydesk.png` |
| `install.teamviewer` | Dashboard Icons | `png/team-viewer.png` |
| `install.steam` | Dashboard Icons | `png/steam.png` |
| `install.epic-games` | Dashboard Icons | `png/epic-games.png` |
| `install.gog-galaxy` | installed app | GOG GALAXY 2.1.10.56 |
| `install.ea-app` | installed app | EA app 13.847.2.6362 |
| `install.ubisoft-connect` | installed app | Ubisoft Connect 175.4.0.13459 |
| `install.vcredist-x64` | none | library mark |
| `install.vcredist-x86` | none | library mark |
| `install.vcredist-2013-x64` | none | library mark |
| `install.vcredist-2013-x86` | none | library mark |
| `install.dotnet-desktop-6` | Dashboard Icons | `png/dotnet.png` |
| `install.dotnet-desktop-8` | Dashboard Icons | `png/dotnet.png` |
| `install.dotnet-desktop-9` | Dashboard Icons | `png/dotnet.png` |
| `install.dotnet-desktop-10` | Dashboard Icons | `png/dotnet.png` |
| `install.temurin-jre-21` | none | library mark |

## How the files are made

The list of sources is in `tools/brand/install-icons.json`, and `tools/brand/Build-InstallIcons.ps1` builds the files (described in the
script header): it trims transparent edges, keeps the proportions and scales the mark down to 64 px on its longer side (a full tile to
56 px, so that all of them look about the same size). A mark that disappears against the dark or light theme gets a plate in that theme
(`plates.txt`).

A new `apps.json` item needs a row in `install-icons.json` and in the table above; without a good file use `"source": "none"`.
