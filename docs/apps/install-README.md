# Instalacja aplikacji – lista `apps.json`

Plik `src/DSOptimizer.Catalog/catalog/apps.json` to lista aplikacji strony „Instalacja”. Ładuje go
`AppsInstallCatalog.Load` (Core). Jest osadzony jako osobny zasób `BuiltInCatalog.AppsInstallSource`
(`DSOptimizer.AppsInstall.apps.json`) i, tak jak `apps-bloat.json`, nie należy do `BuiltInCatalog.Sources` (katalog tweaków).
Program sam niczego nie pobiera. Instaluje winget, wyłącznie ze źródła `winget` (`--source winget`), z weryfikacją hasha
instalatora z manifestu. Wyjątek na tej liście: jedna pozycja pobierana przez program: RustDesk z GitHuba, reguły w `RustDeskSource`
(jedno repozytorium, jeden wydawca podpisu, reguły w kodzie,
nie w tym pliku; dowód w sekcji „RustDesk z GitHuba (spike 2026-10-24)”). Drugi wyjątek jest poza tą listą: `winutil.ps1`
z `ChrisTitusTech/winutil`, reguły w `WinUtilSource`.

## Format

```json
{
  "entries": [
    {
      "id": "install.7zip",
      "wingetId": "7zip.7zip",
      "title": "7-Zip",
      "summary": "Program do pakowania i rozpakowywania archiwów (7z, zip, rar i inne).",
      "category": "tools",
      "match": { "displayName": "7-Zip*", "publisher": "Igor Pavlov" },
      "warning": "opcjonalnie",
      "source": "https://github.com/microsoft/winget-pkgs/tree/master/manifests/7/7zip/7zip"
    }
  ]
}
```

- `id`: stabilny identyfikator w programie, wzorzec `^install\.[a-z0-9-]+$`, unikalny bez rozróżniania wielkości liter.
- `wingetId`: dokładny identyfikator pakietu w źródle `winget`, instalowany zawsze z `--exact`. Wzorzec
  `WingetArguments.IsValidWingetId` (`^[A-Za-z0-9][A-Za-z0-9.+_-]{0,127}$`), unikalny bez rozróżniania wielkości liter.
- `github`: repozytorium GitHuba, z którego wydania program sam pobiera instalator – zamiast `wingetId` (wpis ma dokładnie jedno
  z nich). Dozwolone wyłącznie dla pozycji z listy w kodzie (`GitHubSources`): dziś tylko `install.rustdesk` → `rustdesk/rustdesk`
  (porównanie dokładne); każda inna para = błąd pliku. Adres pobrania, plik, skrót i podpis sprawdza `RustDeskSource`, nie JSON.
- `title`: nazwa w programie, najwyżej 60 znaków.
- `summary`: jedno zdanie po polsku (co to jest), najwyżej 160 znaków; przy instalacji na jedno konto dochodzi drugie zdanie (sekcja „Ostrzeżenia” niżej).
- `category`: jedna z wartości `browsers` (Przeglądarki), `messengers` (Komunikatory), `multimedia` (Multimedia),
  `documents` (Dokumenty), `tools` (Narzędzia), `hardware` (Sprzęt i dyski), `remote-help` (Zdalna pomoc), `games` (Gry),
  `runtimes` (Środowiska uruchomieniowe). Kolejność = kolejność w UI (`InstallCategory`), nazwy wyświetlane z `InstallText.CategoryName`.
  Wpisy w pliku idą w tej samej kolejności kategorii.
- `match`: reguła „czy już zainstalowane”. Format i kod dopasowania są te same co w `apps-bloat.json`: wzorce z `*`, bez regex,
  bez rozróżniania wielkości liter. Reguła ma `packageName` (tylko AppX) **albo** `displayName` i/lub `publisher` (tylko
  Win32; gdy podane są oba, muszą pasować oba). `packageName` razem z `displayName` = błąd. Jedna reguła na wpis. Dopasowanie
  działa na **surowym** odczycie listy zainstalowanych (przed klasyfikacją strony „Aplikacje”), więc wpisy z `SystemComponent`
  i `ParentKeyName` też się liczą. Reguła pochodzi z prawdziwego wpisu Uninstall po instalacji na VM (tabela niżej). Gdy wpisów
  jest kilka (pakiet + składniki MSI), bierzemy ten widoczny dla użytkownika.
- `warning`: opcjonalne ostrzeżenie przy pozycji i w potwierdzeniu serii.
- ikona nie jest polem tego pliku: nowa pozycja potrzebuje wiersza w `tools/brand/install-icons.json` (opis: [icons.md](icons.md)).
- `source`: bezwzględny adres `https` (strona producenta albo manifest w `microsoft/winget-pkgs`; pozycja `github` – strona wydań
  repozytorium, `https://github.com/rustdesk/rustdesk/releases`).

Pola zaznaczenia ani presetów nie ma (decyzja z 2026-10-15: nic nie zaznacza się samo). Test
`AppsInstallCatalogTests.BuiltIn_NoEntryPreselected` pilnuje, że wbudowany plik nie ma innych pól niż powyższe.

Błąd w pliku = `InstallCatalogException(entryId, field, message)` z komunikatem `apps: <id>, pole <pole>: <treść>`. Ten sam
wyjątek dostaje duplikat `id` albo `wingetId` i nieznana kategoria.

## Zasady reguł `match` (z pomiaru)

- Bez wersji w regule. Opera sama zmienia wersję w `DisplayName` kilka minut po instalacji (`Opera Stable 137.0.6036.39` →
  `.63`), a numery wersji mają też 7-Zip, LibreOffice, K-Lite, foobar2000, Everything, CPU-Z, HWMonitor, Signal, VC++ i .NET.
- Bez założeń o typie instalatora. Winget po aktualizacji App Installera (v1.11.510 → v1.29.380 w trakcie serii na Pro) wybrał
  MSI zamiast EXE dla VLC i Notepad++. VLC ma w obu wariantach ten sam wpis (`VLC media player` / `VideoLAN`). Notepad++ ma
  inną nazwę i wydawcę: EXE (Home, v1.11) `Notepad++ (64-bit x64)` / `Notepad++ Team`, MSI (Pro, v1.29) `Notepad++ (x64)` /
  `Notepad++ team (MSI installer)`. Format dopuszcza jedną regułę na wpis, więc reguła obejmuje oba warianty wzorcami:
  `displayName: "Notepad++*"`, `publisher: "Notepad++*"` (bez zmiany formatu).
- Bez wydawcy, gdy program go nie zapisuje (HandBrake) albo jest tłumaczony. Brave zapisuje `Publisher` = `Autorzy Brave` na polskim systemie, więc reguła ma sam
  `displayName: "Brave"` (dokładnie).
- Język w nazwie. Firefox zapisuje `Mozilla Firefox (x64 pl)` (pomiar z `--locale pl-PL`) albo `Mozilla Firefox (x64 en-US)`
  (spike, instalator domyślny). Reguła `Mozilla Firefox (*` obejmuje oba i nie łapie `Mozilla Maintenance Service`.
- Architektura w nazwie. Środowiska uruchomieniowe mają `(x64)`/`(x86)` w regule, więc środowisko x86 nie oznacza pozycji x64
  jako zainstalowanej (`Microsoft Windows Desktop Runtime - 8.* (x64)`, `Microsoft Visual C++ *Redistributable (x64) - 14.*`).
  .NET 8 i 9 zostawiają ten sam widoczny wpis w HKLM32 i wpis `SystemComponent=1` w HKLM 64; oba pasują do reguły.
- Gałąź (HKLM 64/32, HKU) nie wchodzi do reguły. Czytnik listy zainstalowanych programów czyta wszystkie trzy.
- Reguły są tylko Win32. Pakiety AppX doinstalowane obok (NotepadPlusPlus, WinRAR.ShellExtension, AdobeAcrobatReaderCoreApp,
  pakiety PowerToys) nie dają statusu.
- Żadna reguła nie pasuje do wpisów świeżego 26H2 (Microsoft Edge, Edge Update, Edge WebView2 Runtime) ani do składników
  doinstalowanych obok (Mozilla Maintenance Service, Microsoft GameInput, `Microsoft Visual C++ 2022 X64 Minimum Runtime`,
  `Microsoft .NET Runtime`). Reguła Foxit PDF Reader (`Foxit PDF Reader` / `Foxit Software Inc.`, dokładnie) nie łapie płatnego
  edytora tego samego wydawcy (`Foxit PDF Editor`, winget `Foxit.PhantomPDF`; test negatywny na nazwie syntetycznej). Pilnuje tego test `AppsInstallCatalogTests.BuiltIn_MatchFromMeasuredUninstallEntry` na wpisach
  z pomiaru.

## Lista – pozycje z dowodem (64)

Dowód: pomiar VM 2026-10-24 (surowe wyniki poza gitem). `show` = 0 na Home i Pro dla każdej pozycji (w nawiasie typ instalatora
z `show`). „Pro”/„Home” = kod i czas próby bez `--locale` (polecenie programu); `0x8A150061` = już zainstalowane
w fazie `network` albo jako zależność. „Zakres” = gałąź zmierzonego wpisu Uninstall (`winget show` v1.11 nie drukuje zakresu
instalatora): HKU = tylko bieżące konto, HKLM/HKLM32 = cały komputer. „Wpis” = widoczny wpis Uninstall (`DisplayName` /
`Publisher`) po instalacji. `source` = katalog manifestu w `microsoft/winget-pkgs` (istnienie sprawdzone przez GitHub API
2026-10-24 dla każdej pozycji). Foxit PDF Reader doszedł później tego samego dnia: pomiar winget (tylko Pro) i przebieg CLI, surowe wyniki poza gitem.
RustDesk (`install.rustdesk`) nie ma pakietu winget: w kolumnie `wingetId` stoi repozytorium `github`, `show` nie dotyczy, a dowód
to spike VM Home (sekcja „RustDesk z GitHuba (spike 2026-10-24)”); kolumny Pro, Home i „przebieg CLI” pochodzą z przebiegu CLI
z siecią (akapit „RustDesk: przebieg CLI z siecią” niżej; czas `msiexec` z logu MSI `/l*v`).

Pozycje dodane 2026-12-28 (28: Thunderbird, OBS Studio, Audacity, HandBrake, GIMP, Paint.NET, IrfanView, ONLYOFFICE, OpenOffice,
PDF24, qBittorrent, KeePassXC, Total Commander, PuTTY, WinSCP, Advanced IP Scanner, Google Drive, MSI Afterburner,
CrystalDiskInfo, CrystalDiskMark, WizTree, WinDirStat, EA app, Ubisoft Connect, Visual C++ 2013 x64 i x86, .NET 6, Temurin)
mają osobny pomiar, bez `show`: VM Home EN i Pro PL,
winget v1.11.510, polecenie programu bez `--locale`. Na obu VM kod 0, ten sam widoczny wpis Uninstall i `list --id --exact` = 0.
Kolumna `show` podaje dla nich tylko typ instalatora z manifestu (odczyt 2026-12-27). „Przebieg CLI” czterech bibliotek
(Visual C++ 2013 x64 i x86, .NET 6, Temurin) to seria `--install-apps` na Home z próbnym plikiem listy i tymi samymi regułami:
4 × `Installed`, druga seria 4 × `AlreadyInstalled`. PuTTY przeszedł przez CLI także 2026-10-24.
Wszystkie 28 przeszło przez program 2026-12-28 (wersja próbna 4.0.9, build 26300.10251, winget 1.30.320) na Pro EN i Home PL:
28 × `Installed`, druga seria 28 × `AlreadyInstalled`. Kolumna „przebieg CLI” nie powtarza tego wyniku w wierszach.

| `id` | `wingetId` | kategoria | `show` | zakres | Pro | Home | przebieg CLI | wpis | `match` | werdykt | `source` |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `install.chrome` | `Google.Chrome` | browsers | 0 (wix) | komputer (HKLM) | 0 (96 s) | 0 (87 s) | Pro: `Installed` (86 s) | `Google Chrome` / `Google LLC` | `displayName: "Google Chrome"`, `publisher: "Google LLC"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Google/Chrome |
| `install.firefox` | `Mozilla.Firefox` | browsers | 0 (nullsoft) | komputer (HKLM) | 0 (26 s, faza `network`, z `--locale` → 129.0.2) | 0 (23 s, j.w.) | Pro: `Installed` (24 s); Home: `Installed` (24 s) | `Mozilla Firefox (x64 pl)` / `Mozilla`; spike bez `--locale`: `Mozilla Firefox (x64 en-US)` 157.0.1 | `displayName: "Mozilla Firefox (*"`, `publisher: "Mozilla"` | wchodzi (instaluje też `Mozilla Maintenance Service`) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Mozilla/Firefox |
| `install.brave` | `Brave.Brave` | browsers | 0 (exe) | konto (HKU) | 0 (68 s) | – | Pro: `Installed` (44 s) | `Brave` / `Autorzy Brave` | `displayName: "Brave"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/b/Brave/Brave |
| `install.opera` | `Opera.Opera` | browsers | 0 (exe) | konto (HKU) | 0 (35 s) | – | Pro: `Installed` (46 s) | `Opera Stable 137.0.6036.39` / `Opera Software` (po kilku min. `.63`) | `displayName: "Opera Stable*"`, `publisher: "Opera Software"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/Opera/Opera |
| `install.discord` | `Discord.Discord` | messengers | 0 (exe) | konto (HKU) | 0 (11 s) | 0 (14 s) | Pro: `Installed` (33 s); Home: `Installed` (25 s) | `Discord` / `Discord Inc.` (spike); w odczycie tuż po kodzie 0 wpisu jeszcze nie ma, `list --id --exact` kilka sekund później = 0 z nazwą `Discord` (Home i Pro) | `displayName: "Discord"`, `publisher: "Discord Inc."` | wchodzi (wpis z opóźnieniem, odczyt zwrotny do 60 s) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/Discord/Discord |
| `install.telegram` | `Telegram.TelegramDesktop` | messengers | 0 (inno) | konto (HKU) | 0 (19 s) | – | Pro: `Installed` (17 s) | `Telegram Desktop` / `Telegram FZ-LLC` | `displayName: "Telegram Desktop*"`, `publisher: "Telegram FZ-LLC"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/Telegram/TelegramDesktop |
| `install.signal` | `OpenWhisperSystems.Signal` | messengers | 0 (nullsoft) | konto (HKU) | 0 (42 s) | – | Pro: `Installed` (36 s) | `Signal 8.32.0` / `Signal Messenger, LLC` | `displayName: "Signal*"`, `publisher: "Signal Messenger, LLC"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OpenWhisperSystems/Signal |
| `install.zoom` | `Zoom.Zoom` | messengers | 0 (msi) | komputer (HKLM) | 0 (21 s) | – | Pro: `Installed` (30 s) | `Zoom Workplace (64-bit)` / `Zoom` | `displayName: "Zoom Workplace*"`, `publisher: "Zoom"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/z/Zoom/Zoom |
| `install.thunderbird` | `Mozilla.Thunderbird` | messengers | – (nullsoft) | komputer (HKLM) | 0 (14 s) | 0 (16 s) | – | `Mozilla Thunderbird (x64 en-US)` / `Mozilla` 162.0 | `displayName: "Mozilla Thunderbird (*"`, `publisher: "Mozilla"` | wchodzi (instaluje też usługę `Mozilla Maintenance Service`, start ręczny; na polskim Windows winget wybiera instalator en-US i program jest po angielsku) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Mozilla/Thunderbird |
| `install.vlc` | `VideoLAN.VLC` | multimedia | 0 (nullsoft) | komputer (HKLM) | 0 (92 s, v1.29: MSI) | 0 (230 s, EXE) | Pro: `Installed` (25 s); Home: `Installed` (34 s) | `VLC media player` / `VideoLAN` (EXE i MSI) | `displayName: "VLC media player"`, `publisher: "VideoLAN"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/VideoLAN/VLC |
| `install.k-lite` | `CodecGuide.K-LiteCodecPack.Standard` | multimedia | 0 (inno) | komputer (HKLM32) | 0 (103 s) | – | Pro: `Installed` (27 s) | `K-Lite Codec Pack 20.1.0 Standard` / `KLCP` | `displayName: "K-Lite Codec Pack * Standard"`, `publisher: "KLCP"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CodecGuide/K-LiteCodecPack/Standard |
| `install.foobar2000` | `PeterPawlowski.foobar2000` | multimedia | 0 (nullsoft) | komputer (HKLM) | 0 (19 s) | – | Pro: `Installed` (7 s) | `foobar2000 v2.26.1 (x64)` / `Peter Pawlowski` | `displayName: "foobar2000*"`, `publisher: "Peter Pawlowski"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PeterPawlowski/foobar2000 |
| `install.obs-studio` | `OBSProject.OBSStudio` | multimedia | – (nullsoft) | komputer (HKLM32) | 0 (56 s) | 0 (95 s) | – | `OBS Studio` / `OBS Project` 33.0.3 | `displayName: "OBS Studio"`, `publisher: "OBS Project"` | wchodzi (instalator dokłada VC++ 2015-2022 x64 14.40.33810) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/OBSProject/OBSStudio |
| `install.audacity` | `Audacity.Audacity` | multimedia | – (wix) | komputer (HKLM) | 0 (10 s) | 0 (17 s) | – | `Audacity 4.0` / `Audacity` 4.0.2.263060742 | `displayName: "Audacity *"`, `publisher: "Audacity"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Audacity/Audacity |
| `install.handbrake` | `HandBrake.HandBrake` | multimedia | – (nullsoft) | komputer (HKLM32) | 0 (29 s) | 0 (32 s) | – | `HandBrake 1.12.0` / brak wydawcy w rejestrze | `displayName: "HandBrake *"` | wchodzi (winget doinstalowuje zależność `Microsoft.DotNet.DesktopRuntime.10` 10.0.16) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/h/HandBrake/HandBrake |
| `install.gimp` | `GIMP.GIMP.3` | multimedia | – (inno) | konto (HKU) | 0 (48 s) | 0 (37 s) | – | `GIMP 3.2.8` / `The GIMP Team` 3.2.8.0 | `displayName: "GIMP 3.*"`, `publisher: "The GIMP Team"` | wchodzi (nie łapie `GIMP 2.…`) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GIMP/GIMP/3 |
| `install.paint-net` | `dotPDN.PaintDotNet` | multimedia | – (zip, exe) | komputer (HKLM) | 0 (82 s) | 0 (56 s) | – | `Paint.NET` / `dotPDN LLC` 5.2.1 | `displayName: "Paint.NET"`, `publisher: "dotPDN LLC"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/d/dotPDN/PaintDotNet |
| `install.irfanview` | `IrfanSkiljan.IrfanView` | multimedia | – (exe) | komputer (HKLM) | 0 (7 s) | 0 (7 s) | – | `IrfanView 4.76 (64-bit)` / `Irfan Skiljan` 4.76 | `displayName: "IrfanView *"`, `publisher: "Irfan Skiljan"` | wchodzi (w firmie płatny; winget pobiera plik z `download.fileforum.com` i sprawdza hash z manifestu) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/i/IrfanSkiljan/IrfanView |
| `install.onlyoffice` | `ONLYOFFICE.DesktopEditors` | documents | – (inno) | komputer (HKLM) | 0 (59 s) | 0 (58 s) | – | `ONLYOFFICE 10.0.0 (x64)` / `Ascensio System SIA` 10.0.0.169 | `displayName: "ONLYOFFICE *"`, `publisher: "Ascensio System SIA"` | wchodzi (instaluje usługę `ONLYOFFICE Update Service`, start automatyczny, i VC++ 2015-2022 x64 14.44.35211) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/o/ONLYOFFICE/DesktopEditors |
| `install.libreoffice` | `TheDocumentFoundation.LibreOffice` | documents | 0 (msi) | komputer (HKLM) | 0 (118 s, faza `network`) | 0 (104 s, faza `network`) | Pro: `Installed` (73 s) | `LibreOffice 26.8.1.1` / `The Document Foundation` | `displayName: "LibreOffice*"`, `publisher: "The Document Foundation"` | wchodzi (doinstalowuje VC++ x64 jako zależność winget) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TheDocumentFoundation/LibreOffice |
| `install.openoffice` | `Apache.OpenOffice` | documents | – | komputer (HKLM32) | 0 (43 s) | 0 (42 s) | – | `OpenOffice 4.1.17` / `Apache Software Foundation` 4.117.9818 | `displayName: "OpenOffice *"`, `publisher: "Apache Software Foundation"` | wchodzi (w „Zapisz jako” nie ma .docx, .xlsx ani .pptx; dokłada dwa widoczne wpisy VC++ 2008, x64 i x86; instalator w języku Windows: en-US na Home, pl na Pro) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Apache/OpenOffice |
| `install.foxit-reader` | `Foxit.FoxitReader` | documents | 0 (exe – instalator wielojęzyczny `…_L10N_Setup_x64.exe`, w środku MSI) | komputer (HKLM) | 0 (87 s) | – | Pro: `Installed` (80 s) | `Foxit PDF Reader` / `Foxit Software Inc.` 2026.2.1.39815 (`MsiExec.exe /I{0E43C5B8-B377-11F1-8E85-BB2B83F9BAD7}`) | `displayName: "Foxit PDF Reader"`, `publisher: "Foxit Software Inc."` (nie łapie `Foxit PDF Editor`) | wchodzi (instaluje usługę `FoxitReaderUpdateService`, start automatyczny) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Foxit/FoxitReader |
| `install.acrobat-reader` | `Adobe.Acrobat.Reader.64-bit` | documents | 0 (exe) | komputer (HKLM) | 0 (113 s) | – | Pro: `Installed` (168 s) | `Adobe Acrobat (64-bit)` / `Adobe` | `displayName: "Adobe Acrobat*"`, `publisher: "Adobe"` | wchodzi (dodaje AppX `AdobeAcrobatReaderCoreApp` dla konta i do obrazu) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Adobe/Acrobat/Reader/64-bit |
| `install.sumatrapdf` | `SumatraPDF.SumatraPDF` | documents | 0 (exe) | konto (HKU) | 0 (7 s) | 0 (34 s) | Pro: `Installed` (9 s); Home: `Installed` (8 s) | `SumatraPDF` / `Krzysztof Kowalczyk` | `displayName: "SumatraPDF"`, `publisher: "Krzysztof Kowalczyk"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/SumatraPDF/SumatraPDF |
| `install.pdf24` | `geeksoftwareGmbH.PDF24Creator` | documents | – (wix) | komputer (HKLM) | 0 (74 s) | 0 (112 s) | – | `PDF24 Creator` / `geek software GmbH` 11.36.1 | `displayName: "PDF24 Creator"`, `publisher: "geek software GmbH"` | wchodzi (instaluje usługę `PDF24`, start automatyczny, i AppX `PDF24.ExplorerMenu` oraz `PDF24.Wpp` dla konta i do obrazu) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/geeksoftwareGmbH/PDF24Creator |
| `install.7zip` | `7zip.7zip` | tools | 0 (exe) | komputer (HKLM) | 0 (7 s, faza `network`) | 0 (6 s, faza `network`) | Pro: `Installed` (7 s); Home: `Installed` (7 s) | `7-Zip 26.05 (x64)` / `Igor Pavlov` | `displayName: "7-Zip*"`, `publisher: "Igor Pavlov"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/7/7zip/7zip |
| `install.notepadplusplus` | `Notepad++.Notepad++` | tools | 0 (nullsoft) | komputer (HKLM) | 0 (8 s, v1.29: MSI) | 0 (26 s, EXE) | Pro: `Installed` (24 s) | Pro MSI: `Notepad++ (x64)` / `Notepad++ team (MSI installer)`; Home EXE: `Notepad++ (64-bit x64)` / `Notepad++ Team` (+ AppX `NotepadPlusPlus`) | `displayName: "Notepad++*"`, `publisher: "Notepad++*"` | wchodzi (jedna reguła na oba warianty) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/n/Notepad++/Notepad++ |
| `install.everything` | `voidtools.Everything` | tools | 0 (wix) | komputer (HKLM) | 0 (7 s) | – | Pro: `Installed` (14 s) | `Everything 1.4.1.1032 (x64)` / `voidtools` | `displayName: "Everything*"`, `publisher: "voidtools"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/voidtools/Everything |
| `install.powertoys` | `Microsoft.PowerToys` | tools | 0 (burn) | konto (HKU) | 0 (57 s) | – | Pro: `Installed` (43 s) | `PowerToys (Preview) x64` / `Microsoft Corporation` (+ HKLM `PowerToys (Preview)` z `SystemComponent=1`, 5 pakietów AppX) | `displayName: "PowerToys*"`, `publisher: "Microsoft Corporation"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/PowerToys |
| `install.winrar` | `RARLab.WinRAR` | tools | 0 (exe) | komputer (HKLM) | 0 (5 s, instalator `pl` z `--locale`) | – | Pro: `Installed` (12 s) | `WinRAR 7.23 (64-bitowy)` / `win.rar GmbH` (+ AppX `WinRAR.ShellExtension`) | `displayName: "WinRAR*"`, `publisher: "win.rar GmbH"` | wchodzi (program płatny po okresie próbnym) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/RARLab/WinRAR |
| `install.sharex` | `ShareX.ShareX` | tools | 0 (inno) | komputer (HKLM) | 0 (26 s) | – | Pro: `Installed` (41 s) | `ShareX` / `ShareX Team` | `displayName: "ShareX"`, `publisher: "ShareX Team"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/s/ShareX/ShareX |
| `install.qbittorrent` | `qBittorrent.qBittorrent` | tools | – (nullsoft) | komputer (HKLM) | 0 (19 s) | 0 (18 s) | – | `qBittorrent` / `The qBittorrent project` 5.3.2 | `displayName: "qBittorrent"`, `publisher: "The qBittorrent project"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/q/qBittorrent/qBittorrent |
| `install.keepassxc` | `KeePassXCTeam.KeePassXC` | tools | – (wix) | komputer (HKLM) | 0 (12 s) | 0 (12 s) | – | `KeePassXC` / `KeePassXC Team` 2.8.0 | `displayName: "KeePassXC"`, `publisher: "KeePassXC Team"` | wchodzi (doinstalowuje VC++ x64 jako zależność winget; w pierwszym pomiarze była już zainstalowana z OBS Studio, osobna instalacja na czystym Pro i Home ją dodała) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/k/KeePassXCTeam/KeePassXC |
| `install.total-commander` | `Ghisler.TotalCommander` | tools | – (exe) | komputer (HKLM) | 0 (13 s) | 0 (13 s) | – | `Total Commander 64-bit (Remove or Repair)` / `Ghisler Software GmbH` 11.58.1 | `displayName: "Total Commander 64-bit*"`, `publisher: "Ghisler Software GmbH"` | wchodzi (próba 30 dni; nie łapie wersji 32-bitowej) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Ghisler/TotalCommander |
| `install.putty` | `PuTTY.PuTTY` | tools | – (wix) | komputer (HKLM) | 0 (12 s) | 0 (5 s) | Home: `Installed` (2026-10-24, jako `winget:PuTTY.PuTTY`) | `PuTTY release 0.85 (64-bit)` / `Simon Tatham` 0.85.0.0 | `displayName: "PuTTY release *"`, `publisher: "Simon Tatham"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/p/PuTTY/PuTTY |
| `install.winscp` | `WinSCP.WinSCP` | tools | – (inno) | konto (HKU) | 0 (14 s) | 0 (12 s) | – | `WinSCP 6.7.2` / `Martin Prikryl` 6.7.2 | `displayName: "WinSCP *"`, `publisher: "Martin Prikryl"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/WinSCP/WinSCP |
| `install.advanced-ip-scanner` | `Famatech.AdvancedIPScanner` | tools | – (inno) | komputer (HKLM32) | 0 (11 s) | 0 (9 s) | – | `Advanced IP Scanner 2.5.1` / `Famatech` 2.5.4594.1 | `displayName: "Advanced IP Scanner *"`, `publisher: "Famatech"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/f/Famatech/AdvancedIPScanner |
| `install.google-drive` | `Google.GoogleDrive` | tools | – (exe) | komputer (HKLM) | 0 (80 s) | 0 (76 s) | – | `Google Drive` / `Google LLC` 135.0.1.0 | `displayName: "Google Drive"`, `publisher: "Google LLC"` | wchodzi (instaluje usługi `GoogleUpdaterService…` i `GoogleUpdaterInternalService…`, start automatyczny) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Google/GoogleDrive |
| `install.cpu-z` | `CPUID.CPU-Z` | hardware | 0 (inno) | komputer (HKLM) | 0 (5 s) | – | Pro: `Installed` (7 s) | `CPUID CPU-Z 3.01` / `CPUID, Inc.` | `displayName: "CPUID CPU-Z*"`, `publisher: "CPUID, Inc."` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CPUID/CPU-Z |
| `install.hwmonitor` | `CPUID.HWMonitor` | hardware | 0 (inno) | komputer (HKLM) | 0 (5 s) | – | Pro: `Failed` `0x80004004` (winget „Cancelling operation”, program zainstalowany – `--list-install` = `true`; po poprawce = `NotConfirmed`); Home (ponowienie): `Installed` (8 s) | `CPUID HWMonitor 1.68` / `CPUID, Inc.` | `displayName: "CPUID HWMonitor*"`, `publisher: "CPUID, Inc."` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CPUID/HWMonitor |
| `install.gpu-z` | `TechPowerUp.GPU-Z` | hardware | 0 (exe) | komputer (HKLM32) | 0 (23 s) | – | Pro: `Installed` (19 s) | `TechPowerUp GPU-Z` / `TechPowerUp` | `displayName: "TechPowerUp GPU-Z"`, `publisher: "TechPowerUp"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TechPowerUp/GPU-Z |
| `install.hwinfo` | `REALiX.HWiNFO` | hardware | 0 (inno – wpis `…_is1`; licencja „Proprietary”, wersja darmowa) | komputer (HKLM) | 0 (10 s; instalator sam uruchamia HWiNFO64 po instalacji) | – | Pro: przebieg CLI – do uzupełnienia | `HWiNFO® 64` (znak U+00AE) / `Martin Malik, REALiX s.r.o.` | `displayName: "HWiNFO* 64"`, `publisher: "Martin Malik, REALiX s.r.o."` | wchodzi (dodane 2026-10-26) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/r/REALiX/HWiNFO |
| `install.msi-afterburner` | `Guru3D.Afterburner` | hardware | – (zip, nullsoft) | komputer (HKLM32) | 0 (144 s) | 0 (130 s) | – | `MSI Afterburner 4.6.6` / `MSI Co., LTD` 4.6.6 | `displayName: "MSI Afterburner *"`, `publisher: "MSI Co., LTD"` | wchodzi (dokłada `RivaTuner Statistics Server 7.3.7` i VC++ 2015-2022 x86 i x64 14.44.35211) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/Guru3D/Afterburner |
| `install.crystaldiskinfo` | `CrystalDewWorld.CrystalDiskInfo` | hardware | – (inno) | komputer (HKLM) | 0 (10 s) | 0 (8 s) | – | `CrystalDiskInfo 9.9.6` / `Crystal Dew World` 9.9.6 | `displayName: "CrystalDiskInfo *"`, `publisher: "Crystal Dew World"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CrystalDewWorld/CrystalDiskInfo |
| `install.crystaldiskmark` | `CrystalDewWorld.CrystalDiskMark` | hardware | – (inno) | komputer (HKLM) | 0 (7 s) | 0 (7 s) | – | `CrystalDiskMark 9.0.4` / `Crystal Dew World` 9.0.4 | `displayName: "CrystalDiskMark *"`, `publisher: "Crystal Dew World"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/c/CrystalDewWorld/CrystalDiskMark |
| `install.wiztree` | `AntibodySoftware.WizTree` | hardware | – (inno) | komputer (HKLM) | 0 (12 s) | 0 (9 s) | – | `WizTree v4.35` / `Antibody Software` 4.35 | `displayName: "WizTree v*"`, `publisher: "Antibody Software"` | wchodzi (w firmie płatny) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/AntibodySoftware/WizTree |
| `install.windirstat` | `WinDirStat.WinDirStat` | hardware | – (wix) | komputer (HKLM) | 0 (9 s) | 0 (6 s) | – | `WinDirStat 2.9.3` / `WinDirStat Team` 2.9.3 | `displayName: "WinDirStat *"`, `publisher: "WinDirStat Team"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/w/WinDirStat/WinDirStat |
| `install.rustdesk` | `github`: `rustdesk/rustdesk` | remote-help | – (brak w winget; GitHub API `releases/latest`: `1.5.0`, MSI) | komputer (HKLM) | 0 (`msiexec` 3,7 s, przebieg CLI) | 0 (`msiexec` 3,5 s, przebieg CLI; spike 7,5 s) | Pro (z 7-Zip): `Installed` (7,6 s), drugi raz `AlreadyInstalled`; Home: `Installed` (7,2 s), drugi raz `AlreadyInstalled` | `RustDesk` / `Purslane Tech Pte. Ltd.` 1.5.0.29846474 (HKLM 64, MSI `{9D5F8A39-0D7B-4BC4-851D-DA8501D03DE7}`, `MsiExec.exe /X{…}`) | `displayName: "RustDesk"`, `publisher: "Purslane Tech*"` (nie łapie `RustDesk Client`) | wchodzi (spike Home: `msiexec` kod 0 w 7,5 s; instaluje usługę `RustDesk`, 2 reguły zapory, skróty pulpit/Start/Autostart wszystkich kont) | https://github.com/rustdesk/rustdesk/releases |
| `install.anydesk` | `AnyDesk.AnyDesk` | remote-help | 0 (exe) | komputer (HKLM32) | 0 (12 s) | 0 (65 s) | Pro: `Installed` (13 s) | `AnyDesk` / `AnyDesk Software GmbH` | `displayName: "AnyDesk"`, `publisher: "AnyDesk Software GmbH"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/AnyDesk/AnyDesk |
| `install.teamviewer` | `TeamViewer.TeamViewer` | remote-help | 0 (wix w zip) | komputer (HKLM) | 0 (21 s) | – | Pro: `Installed` (23 s); Home: `Installed` (18 s) | `TeamViewer` / `TeamViewer` | `displayName: "TeamViewer"`, `publisher: "TeamViewer"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/t/TeamViewer/TeamViewer |
| `install.steam` | `Valve.Steam` | games | 0 (nullsoft) | komputer (HKLM32) | 0 (5 s) | 0 (8 s) | Pro: `Installed` (7 s) | `Steam` / `Valve Corporation` | `displayName: "Steam"`, `publisher: "Valve Corporation"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/v/Valve/Steam |
| `install.epic-games` | `EpicGames.EpicGamesLauncher` | games | 0 (wix) | komputer (HKLM) | 0 (54 s) | – | Pro: `Installed` (39 s) | `Epic Games Launcher` / `Epic Games, Inc.` (+ `Microsoft GameInput`) | `displayName: "Epic Games Launcher"`, `publisher: "Epic Games, Inc."` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/EpicGames/EpicGamesLauncher |
| `install.gog-galaxy` | `GOG.Galaxy` | games | 0 (inno) | komputer (HKLM) | 0 (42 s) | – | Pro: `Installed` (42 s); Home: `Installed` (51 s) | `GOG GALAXY` / `GOG.com` | `displayName: "GOG GALAXY"`, `publisher: "GOG.com"` | wchodzi (dokłada VC++ 2015-2022 x86 i x64 14.51.36231; pomiar 2026-12-28, Home) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/g/GOG/Galaxy |
| `install.ea-app` | `ElectronicArts.EADesktop` | games | – (burn) | komputer (HKLM32) | 0 (30 s) | 0 (50 s) | – | `EA app` / `Electronic Arts` 13.847.2.6362 (+ HKLM `SystemComponent=1` o tej samej nazwie) | `displayName: "EA app"`, `publisher: "Electronic Arts"` | wchodzi (instaluje usługę `EABackgroundService`, start ręczny, i VC++ 2010 x86, na Home także 2012 i 2013) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/ElectronicArts/EADesktop |
| `install.ubisoft-connect` | `Ubisoft.Connect` | games | – (nullsoft) | komputer (HKLM32) | 0 (23 s) | 0 (22 s) | – | `Ubisoft Connect` / `Ubisoft` 175.4.13459 | `displayName: "Ubisoft Connect"`, `publisher: "Ubisoft"` | wchodzi (instaluje usługę `UpcElevationService`, start ręczny) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/u/Ubisoft/Connect |
| `install.vcredist-x64` | `Microsoft.VCRedist.2015+.x64` | runtimes | 0 (burn) | komputer (HKLM32) | `0x8A150061` (zależność LibreOffice z fazy `network`); spike: 0 (7 s) | `0x8A150061` (j.w.) | Pro: `Installed` (11 s); Home (ponowienie): `Installed` (11 s) | `Microsoft Visual C++ v14 Redistributable (x64) - 14.51.36247` / `Microsoft Corporation` (+ 2 × HKLM `SystemComponent=1`) | `displayName: "Microsoft Visual C++ *Redistributable (x64) - 14.*"`, `publisher: "Microsoft Corporation"` (łapie też nazwę `Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.51.36231` z serii CLI na Home) | wchodzi (instalacja: spike i zależność winget) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/VCRedist/2015+/x64 |
| `install.vcredist-x86` | `Microsoft.VCRedist.2015+.x86` | runtimes | 0 (burn) | komputer (HKLM32) | 0 (9 s) | – | Pro: `Installed` (8 s) | `Microsoft Visual C++ v14 Redistributable (x86) - 14.51.36247` / `Microsoft Corporation` (+ 2 × `SystemComponent=1`) | `displayName: "Microsoft Visual C++ *Redistributable (x86) - 14.*"`, `publisher: "Microsoft Corporation"` (łapie też `… 2015-2022 Redistributable (x86) - 14.51.36231` z serii CLI na Home) | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/VCRedist/2015+/x86 |
| `install.vcredist-2013-x64` | `Microsoft.VCRedist.2013.x64` | runtimes | – (burn) | komputer (HKLM32) | 0 (10 s) | 0 (12 s) | Home: `Installed` (2026-12-27) | `Microsoft Visual C++ 2013 Redistributable (x64) - 12.0.40664` / `Microsoft Corporation` (+ 2 × HKLM `SystemComponent=1`) | `displayName: "Microsoft Visual C++ 2013 Redistributable (x64) - 12.*"`, `publisher: "Microsoft Corporation"` | wchodzi (po końcu wsparcia) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/VCRedist/2013/x64 |
| `install.vcredist-2013-x86` | `Microsoft.VCRedist.2013.x86` | runtimes | – (burn) | komputer (HKLM32) | 0 (7 s) | 0 (7 s) | Home: `Installed` (2026-12-27) | `Microsoft Visual C++ 2013 Redistributable (x86) - 12.0.40664` / `Microsoft Corporation` (+ 2 × HKLM32 `SystemComponent=1`) | `displayName: "Microsoft Visual C++ 2013 Redistributable (x86) - 12.*"`, `publisher: "Microsoft Corporation"` | wchodzi (po końcu wsparcia) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/VCRedist/2013/x86 |
| `install.dotnet-desktop-6` | `Microsoft.DotNet.DesktopRuntime.6` | runtimes | – (burn) | komputer (HKLM32) | 0 (12 s) | 0 (14 s) | Home: `Installed` (2026-12-27) | `Microsoft Windows Desktop Runtime - 6.0.36 (x64)` / `Microsoft Corporation` (+ 4 × HKLM `SystemComponent=1`) | `displayName: "Microsoft Windows Desktop Runtime - 6.* (x64)"`, `publisher: "Microsoft Corporation"` | wchodzi (po końcu wsparcia) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/DotNet/DesktopRuntime/6 |
| `install.dotnet-desktop-8` | `Microsoft.DotNet.DesktopRuntime.8` | runtimes | 0 (burn) | komputer (HKLM32) | 0 (13 s) | – | Pro: `Installed` (12 s); Home: `Installed` (17 s) | `Microsoft Windows Desktop Runtime - 8.0.32 (x64)` / `Microsoft Corporation` (+ 4 × HKLM `SystemComponent=1`) | `displayName: "Microsoft Windows Desktop Runtime - 8.* (x64)"`, `publisher: "Microsoft Corporation"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/DotNet/DesktopRuntime/8 |
| `install.dotnet-desktop-9` | `Microsoft.DotNet.DesktopRuntime.9` | runtimes | 0 (burn) | komputer (HKLM32) | 0 (11 s) | – | Pro: `Installed` (13 s) | `Microsoft Windows Desktop Runtime - 9.0.21 (x64)` / `Microsoft Corporation` (+ 4 × HKLM `SystemComponent=1`) | `displayName: "Microsoft Windows Desktop Runtime - 9.* (x64)"`, `publisher: "Microsoft Corporation"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/DotNet/DesktopRuntime/9 |
| `install.dotnet-desktop-10` | `Microsoft.DotNet.DesktopRuntime.10` | runtimes | – | komputer (HKLM32) | – | – | Pro: `Installed` (15 s); Home: `Installed` (16 s) | `Microsoft Windows Desktop Runtime 10.0.14 (x64)` / `Microsoft Corporation` (bez myślnika po „Runtime”, inaczej niż 8 i 9; + 4 × HKLM `SystemComponent=1`) | `displayName: "Microsoft Windows Desktop Runtime 10.* (x64)"`, `publisher: "Microsoft Corporation"` | wchodzi | https://github.com/microsoft/winget-pkgs/tree/master/manifests/m/Microsoft/DotNet/DesktopRuntime/10 |
| `install.temurin-jre-21` | `EclipseAdoptium.Temurin.21.JRE` | runtimes | – (wix) | komputer (HKLM) | 0 (9 s) | 0 (15 s) | Home: `Installed` (2026-12-27) | `Eclipse Temurin JRE with Hotspot 21.0.13.1+2 (x64)` / `Eclipse Adoptium` 21.0.13.10002 | `displayName: "Eclipse Temurin JRE with Hotspot 21.* (x64)"`, `publisher: "Eclipse Adoptium"` | wchodzi (nie łapie JDK; `JAVA_HOME`, `PATH` i `.jar` odczytane po instalacji) | https://github.com/microsoft/winget-pkgs/tree/master/manifests/e/EclipseAdoptium/Temurin/21/JRE |

Zasada dowodu (pomiar 2026-10-24): każda pozycja winget ma `show` = 0, a każda przeszła pełną instalację z odczytem wpisu Uninstall na Pro
(Discord – wpis z opóźnieniem, niżej). VC++ x64 w głównym pomiarze (Pro i Home) dał tylko `0x8A150061`, bo winget doinstalował go wcześniej
jako zależność LibreOffice; własne `install` z odczytem zwrotnym przeszło w spike'u Pro (0, 7 s) i w serii CLI
(Pro `Installed`, 11 s; Home – ponowienie – `Installed`, 11 s). Na Home przeszło po jednej pozycji z każdej kategorii: Chrome
i Firefox, Discord, VLC, SumatraPDF i LibreOffice, Notepad++ i 7-Zip, AnyDesk, Steam (VC++ x64 tylko jako zależność
LibreOffice), a do tego PuTTY (wtedy spoza listy). Żadna pozycja nie zostaje na liście tylko z reguły „ta sama rodzina instalatora”.

Discord: zaraz po kodzie 0 wpisu Uninstall jeszcze nie było (Home i Pro), ale `winget list --id Discord.Discord --exact`
uruchomiony kilka sekund później zwrócił 0 z wierszem `Discord`, a spike odczytał wpis HKU `Discord` / `Discord Inc.`. Odczyt
zwrotny programu czeka do 60 s, więc pozycja zostaje.

Najdłuższa instalacja: VLC na Home, 230 s (EXE). Limit `InstallTimeouts.PerApp` = 30 min zostaje (zmiana byłaby potrzebna
dopiero przy instalacji dłuższej niż 7 min).

### Przebieg CLI z siecią (2026-10-24)

Kolumna „przebieg CLI” = wynik pozycji w serii `DSOptimizer.exe --install-apps … --out …` uruchomionej jako `dso` z zadania
Harmonogramu (`tests/vm/explore/Invoke-E4CExploration.ps1 -Phase cli-install`, sieć `Default Switch` tylko na czas fazy), czas
= od zdarzenia `Started` do zdarzenia wyniku w journalu (pobranie, instalacja i odczyt zwrotny). Surowe wyniki: poza gitem.

- **Pro, cała lista (32) w jednej serii:** 31 × `Installed` („Zainstalowano i sprawdzono.”), 1 × `Failed` (HWMonitor), kod CLI 1,
  17 min 13 s. `--list-install` po serii: 32/32 `installed = true`. Journal: 32 wpisy `app-install`, każdy `Started` → wynik.
  App Installer zaktualizował się w trakcie serii (winget v1.11.510 przed, v1.29.380 po); Notepad++ przyszedł jeszcze jako EXE.
- **HWMonitor na Pro:** winget po „Starting package install…” wypisał „Cancelling operation”, „Installation abandoned” i zakończył się
  `0x80004004` (E_ABORT), a instalator Inno w logu `--log` doszedł do „Installation process succeeded” i zapisał wpis Uninstall.
  Najbardziej prawdopodobna przyczyna: przerwanie winget przez aktualizację App Installera w tym samym czasie (niezmierzone wprost).
  Ponowienie na Home (VC++ x64 + HWMonitor, winget v1.11.510): oba `Installed`, kod 0. Pozycja zostaje.
  Po późniejszej poprawce ten sam przebieg dałby „Nie potwierdzono – winget zakończył się kodem 0x80004004, ale
  program jest widoczny na liście zainstalowanych; sprawdź log winget” (`NotConfirmed`, kod CLI 4 zamiast 1): po nieznanym kodzie
  pozycja listy dostaje jeden świeży odczyt, a widoczny program nigdy nie jest „Zainstalowano”, bo kod może też oznaczać
  instalację przerwaną w połowie. Wynik nie był mierzony ponownie na VM (wymaga powtórzenia samoaktualizacji App Installera).
- **Home (po jednej pozycji z kategorii, inne niż w głównym pomiarze na Home) + `winget:PuTTY.PuTTY`:** 9/9 `Installed`, kod CLI 0,
  3 min 34 s; PuTTY potwierdzony przez `winget list --id --exact` (`Installed`, nie `InstalledUnverified`). `--list-install`:
  8 pozycji listy z tej serii = `installed = true`. Winget bez aktualizacji (v1.11.510).
- **Discord:** wpis HKU pojawił się po wyjściu winget – „Zainstalowano i sprawdzono.” ok. 14 s (Home) i 20 s (Pro) po linii
  „Successfully installed”, czyli w oknie 60 s. Dłużej czekał tylko Adobe Acrobat Reader (ok. 30 s, Pro).
- **VC++ jako składnik innego instalatora:** na Home jeden z instalatorów serii (bez zależności winget w wyjściu; z logów nie da się rozstrzygnąć który) doinstalował
  `Microsoft Visual C++ 2015-2022 Redistributable (x64)` i `(x86)` – 14.51.36231 (starsza nazwa wpisu). Wcześniejsza reguła go nie
  rozpoznawała (`installed = false`); ponowienie `install.vcredist-x64` na Home dało `Installed` (kod 0), czyli winget doinstalował
  wersję v14 obok starszej. Od późniejszej poprawki reguła ` - 14.*` łapie oba warianty nazwy, więc taka pozycja
  dostaje status „Zainstalowana” i nie startuje.

- **Foxit PDF Reader (2026-10-24, po zamknięciu serii CLI, tylko Pro):** `--install-apps install.foxit-reader` jako `dso` z zadania
  Harmonogramu (jednorazowy skrypt na helperach `Invoke-E4CExploration.ps1`: faza `cli-install` z listą ograniczoną do tej pozycji):
  `Installed` („Zainstalowano i sprawdzono.”, wersja 2026.2.1.39815), kod CLI 0, 80 s od `Started` do wyniku (cały proces CLI 90 s),
  winget v1.11.510 bez aktualizacji. `--list-install`: `install.foxit-reader` = `installed = true`, pozostałe 32 = `false`. Journal: jeden
  wpis `app-install` (`Started` → `Installed`). Nowe po instalacji: jeden wpis Uninstall (HKLM 64, MSI, bez `QuietUninstallString`),
  usługa `FoxitReaderUpdateService` („Foxit PDF Reader Update Service”, `Auto`, `LocalSystem`, uruchomiona), żadnych nowych pakietów AppX
  (poza pobranym przez winget źródłem `Microsoft.Winget.Source`) ani wpisów `Run` (HKLM 64/32, HKU konta). Język: pakiet wielojęzyczny (`packagelang` = `ml`, foldery `Lang\<kultura>` w tym `pl-PL`),
  opis aplikacji w rejestrze (`Capabilities\ApplicationDescription`) po polsku; języka okna nie sprawdzano (program nie był uruchamiany).

### RustDesk: przebieg CLI z siecią (2026-10-24)

`tests/vm/explore/Invoke-E4CExploration.ps1 -Phase cli-install -CliIds … -CliRepeat` na czystych VM (`czysta-26H2`, winget v1.11.510
bez aktualizacji), `DSOptimizer.exe --install-apps … --out …` jako `dso` z zadania Harmonogramu (Interactive + Highest), sieć
`Default Switch` tylko na czas fazy. Czas pozycji = od zdarzenia `Started` do wyniku w journalu (UTC; zapytanie API, pobranie
26 345 472 B, SHA256, podpis, `msiexec`, odczyt zwrotny). Rozmiar MSI 1.5.0 nie występuje w artefaktach tego przebiegu (CLI go nie
zapisuje, a pobranie o innym rozmiarze niż `size` z API kończy się porażką): źródło to spike (plik `download.json` z surowych wyników, poza gitem), pole `Size` wpisu `rustdesk-1.5.0-x86_64.msi` (= `size` z API dla
tego samego wydania 1.5.0). „Cały proces” = `Seconds` z `raw/cli-install.result.json` (czas zadania Harmonogramu, ze
startem procesu), nie `startedAt` → `finishedAt` raportu CLI. Czasy `msiexec` z linii logu MSI – czas lokalny VM (UTC+2), stąd
12:16 obok 10:16 w journalu. Surowe wyniki poza gitem
(`e4c.json`, `raw/cli-install.json`, `raw/cli-install.result.json`, `raw/cli-install-again.json`, `raw/cli-install-again.result.json`,
`raw/cli-list.json`, `raw/journal.json`, log MSI).

- **Pro – seria mieszana `install.7zip,install.rustdesk`:** 7-Zip `Installed` (winget `0x00000000`, 26.05, 10,1 s), RustDesk
  `Installed` „Zainstalowano i sprawdzono.” (`source = github`, `msiCode` 0, `wingetCode` null, `version` 1.5.0, 7,6 s; `msiexec`
  12:16:16,8 → 12:16:20,5 czasu lokalnego VM (UTC+2) = 3,7 s), kod CLI 0, cały proces 27,7 s (`Seconds` z `raw/cli-install.result.json`;
  raport CLI `startedAt` → `finishedAt` = 25,3 s). `--list-install`: `install.rustdesk` `installed = true`,
  `source = github`, `gitHub = rustdesk/rustdesk`. Druga seria (`-CliRepeat`): obie pozycje `AlreadyInstalled` „Była już
  zainstalowana – nic nie uruchomiono.”, kod 0, 4,6 s (`Seconds` z `raw/cli-install-again.result.json`; bez nowego wpisu w historii zmian i nowego logu MSI; brak zapytania do GitHuba na tej ścieżce pilnuje test
  `AppInstallEngineGitHubTests.MatchedBeforeRun_AlreadyInstalled_NoHttp` – ruchu sieciowego VM nie mierzono).
- **Home – sam `install.rustdesk`:** `Installed` (`msiCode` 0, 1.5.0, 7,2 s; `msiexec` 12:13:53,8 → 12:13:57,3 czasu lokalnego VM
  = 3,5 s), kod CLI 0, proces 17 s (`Seconds` z `raw/cli-install.result.json`; raport CLI `startedAt` → `finishedAt` = 12,9 s);
  `--list-install` `installed = true`, `source = github`; druga seria `AlreadyInstalled`, kod 0, 3,6 s (`Seconds` z
  `raw/cli-install-again.result.json`).
- **Journal (obie VM):** jeden wpis `app-install` RustDesk – `Started` „github: rustdesk/rustdesk” → `Installed` „github:
  rustdesk/rustdesk, wersja 1.5.0, log: C:\ProgramData\DSOptimizer\logs\winget\rustdesk-msi-<czas>.log”, status `Active`
  (na Pro przed nim wpis 7-Zip). Drugi przebieg nie dopisał wpisu.
- **Po serii (tylko odczyt w VM):** `C:\ProgramData\DSOptimizer\downloads` istnieje i nie ma plików (MSI usunięty), log MSI
  `logs\winget\rustdesk-msi-*.log` (ok. 390 KB, „Product: RustDesk -- Installation completed successfully.”), usługa `RustDesk`
  („RustDesk Service”, `Automatic`, `Running`), 2 reguły zapory „RustDesk Service” (przychodząca i wychodząca, zezwalaj) – jak
  w spike'u. Nowy wpis Uninstall: HKLM 64 `{9D5F8A39-0D7B-4BC4-851D-DA8501D03DE7}` `RustDesk` / `Purslane Tech Pte. Ltd.`
  1.5.0.29846474 (na Pro dodatkowo `7-Zip 26.05 (x64)`); nic nie zniknęło ani się nie zmieniło.
- Na końcu obie VM: revert `czysta-26H2`, karta bez przełącznika, `Off` (`cleanup.Ok = true`, sprawdzone `Get-VM`/`Get-VMNetworkAdapter`).

### RustDesk z GitHuba (spike 2026-10-24)

RustDesk nie ma pakietu w źródle `winget` (`show` = `0x8A150014`, sekcja „Odrzucone”), więc pozycja `install.rustdesk` pobiera
oficjalny MSI z wydania GitHuba. Spike: VM
`DSO-26H2-Home` (26300), konto `dso` z zadania Harmonogramu (jak po UAC), sieć `Default Switch` tylko na czas spike'a, potem revert.
Surowe wyniki poza gitem (`releases.json`, `download.json`, `install.json`, `diff.json`,
`timeline.txt`, `msi-install.log`); wyniki badania API i kodu także poza gitem.

- **Wersja:** `GET https://api.github.com/repos/rustdesk/rustdesk/releases/latest` = tag `1.5.0` (2026-09-30), `prerelease=false`,
  poprzednie `1.4.9`; `nightly` to osobne wydanie prerelease, które `latest` pomija.
- **Plik:** `rustdesk-1.5.0-x86_64.msi`, 26 345 472 B. Nazwa zawiera wersję, więc adres bierzemy z API.
- **Skrót:** pole `digest` z API (`sha256:624fe792…77580495`) = `Get-FileHash` pobranego pliku; tak samo dla 1.4.9 i dla wariantów EXE.
- **Pobranie:** `browser_download_url` na `github.com` → przekierowanie na `release-assets.githubusercontent.com`, 0,8 s.
- **Podpis (MSI i EXE, 1.5.0 i 1.4.9):** `Valid`; Subject `CN=PURSLANE, O=PURSLANE, S=North West, C=SG, …, SERIALNUMBER=53481265A`;
  Issuer `CN=Sectigo Public Code Signing CA EV R36` (Sectigo Limited); certyfikat ważny do 2028-02-22; znacznik czasu Sectigo
  (`Sectigo Public Time Stamping Signer R37`).
- **Podpis (MSI 1.5.5 z 2026-12-08, odczyt 2026-12-27):** `Valid`; Subject `CN=Purslane, O=Purslane, L=Singapore, C=SG,
  SERIALNUMBER=53481265A, …`; Issuer DigiCert (`DigiCert Trusted G4 Code Signing RSA4096 SHA384 2021 CA1`); certyfikat ważny
  do 2028-02-11. Ten sam wydawca i numer rejestrowy, inny wystawca certyfikatu i inna wielkość liter w nazwie.
- **Reguła podpisu:** program przypina wydawcę, nie odcisk: `O` równe `Purslane` albo zaczynające się od `Purslane` i spacji
  (np. `Purslane Tech Pte. Ltd.`), bez rozróżniania wielkości liter, oraz dokładnie `C=SG` i `SERIALNUMBER=53481265A`; każde pole
  dokładnie raz.
- **Instalacja:** `%SystemRoot%\System32\msiexec.exe /i "<msi>" /qn /norestart /l*v "<log>"` jako `dso` = kod 0 w 7,5 s.
- **Wpis Uninstall:** HKLM 64 `{9D5F8A39-0D7B-4BC4-851D-DA8501D03DE7}`, `DisplayName` = `RustDesk`, `Publisher` =
  `Purslane Tech Pte. Ltd.`, `DisplayVersion` = `1.5.0.29846474`, `UninstallString` = `MsiExec.exe /X{9D5F8A39-0D7B-4BC4-851D-DA8501D03DE7}`,
  bez `QuietUninstallString` i `SystemComponent`. Drugi nowy wpis w tym samym diffie to `Microsoft OneDrive` w HKU konta (wydawca
  Microsoft Corporation) – nie należy do RustDesk.
- **Dodatki:** usługa `RustDesk` („RustDesk Service”, automatyczna, uruchomiona); 2 reguły zapory „RustDesk Service” (przychodząca
  i wychodząca, zezwalaj); skróty: pulpit publiczny (`C:\Users\Public\Desktop\RustDesk.lnk`), menu Start (`RustDesk\RustDesk.lnk`,
  `Uninstall RustDesk.lnk`) i Autostart wszystkich kont (`…\Start Menu\Programs\Startup\RustDesk Tray.lnk`); po 20 s procesy
  `RustDesk` jako SYSTEM (sesja 0 i 1) i jako `dso`. Stąd ostrzeżenie pozycji (dosłownie w `apps.json`).
- **Reguła `match`:** `displayName: "RustDesk"` (dokładnie), `publisher: "Purslane Tech*"`; nie łapie podobnej nazwy tego samego
  wydawcy (`RustDesk Client`, test negatywny na nazwie syntetycznej).

### Ostrzeżenia (`warning`) z pomiaru

- **Tylko dla bieżącego konta** (wpis w HKU): Brave, Opera, Discord, Telegram, Signal, SumatraPDF, PowerToys, GIMP, WinSCP. Zdanie
  „Instaluje się tylko dla bieżącego konta Windows.” jest na końcu opisu (`summary`), nie w `warning`: to informacja, a opis widać
  przy pozycji i w potwierdzeniu serii.
- **Dodatkowe składniki:** Firefox → usługa `Mozilla Maintenance Service`, LibreOffice → Microsoft Visual C++ v14
  Redistributable (x64) (zależność winget), Epic Games Launcher → Microsoft GameInput, Adobe Acrobat Reader → pakiet AppX
  `AdobeAcrobatReaderCoreApp` (konto i obraz systemu), PowerToys → 5 pakietów AppX, WinRAR → `WinRAR.ShellExtension`,
  Notepad++ (instalator EXE) → `NotepadPlusPlus`, Foxit PDF Reader → usługa `FoxitReaderUpdateService` (start automatyczny).
- **Dodatkowe składniki (2026-12-28):** Thunderbird → usługa `Mozilla Maintenance Service` (start ręczny), ONLYOFFICE → usługa
  `ONLYOFFICE Update Service` (start automatyczny) i Visual C++ 2015-2022 x64, OBS Studio → Visual C++ 2015-2022 x64,
  Apache OpenOffice → Visual C++ 2008 x64 i x86, PDF24 Creator → usługa `PDF24` (start automatyczny) i dwa pakiety AppX (konto
  i obraz systemu). KeePassXC → Microsoft Visual C++ v14 Redistributable (x64) (zależność winget; zmierzone osobno
  na czystym Pro i Home).
- **Dodatkowe składniki programów dodanych tego samego dnia później:** HandBrake → .NET Desktop Runtime 10 (zależność winget),
  MSI Afterburner → RivaTuner Statistics Server i Visual C++ 2015-2022 x86 i x64, Google Drive → dwie usługi Google Updater (start
  automatyczny), EA app → usługa `EABackgroundService` (start ręczny) i starsze Visual C++, Ubisoft Connect → usługa
  `UpcElevationService` (start ręczny). GOG Galaxy (starsza pozycja, zmierzona tego dnia na Home) → Visual C++ 2015-2022 x86 i x64.
- **Licencje (strony producentów, odczyt 2026-12-28):** IrfanView „only for private, non-commercial use”, „Companies
  and most state organisations need user/device licenses”; darmowy także dla szkół i organizacji charytatywnych
  (https://www.irfanview.com/eula.htm), WizTree „free for PERSONAL USE ONLY” (https://diskanalyzer.com/eula), Total Commander
  „test it for a period of 30 days” (https://www.ghisler.com/order.htm) – mają ostrzeżenie. PDF24 Creator
  (https://tools.pdf24.org/en/creator) i Paint.NET (https://paint.net/license.html) są darmowe także w firmie. Strona Advanced IP
  Scanner nic o tym nie mówi, więc program też nie.
- **Apache OpenOffice (Pro PL):** w „Zapisz jako” nie ma `.docx`, `.xlsx` ani `.pptx`. Plik `.docx` otwiera się w Writerze;
  `.xlsx` i `.pptx` program ma tylko w filtrach importu (plików nie otwierano).
- **Thunderbird (Pro PL):** interfejs po angielsku.
- **Temurin JRE 21:** po instalacji (2026-12-27, Home) są `JAVA_HOME`, wpis w `PATH` komputera i skojarzenie `.jar` z `javaw.exe`.
- **Koniec wsparcia Visual C++ 2013 i .NET 6:** Microsoft oznacza VC++ 2013 jako „no longer supported”
  (https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist),
  a wsparcie Visual Studio 2013 z tym pakietem skończyło się w kwietniu 2024
  (https://learn.microsoft.com/en-us/lifecycle/products/visual-studio-2013). .NET 6 ma koniec wsparcia 2024-11-12
  (`releases-index.json`). Zostają na liście, bo wymagają ich starsze programy.
- **WinRAR:** „Program płatny po okresie próbnym.”
- **Koniec wsparcia .NET 8 i 9:** „Microsoft zakończył wsparcie tej wersji 10 listopada 2026. Instaluj ją tylko, gdy wymaga jej konkretny
  program.” Według `releases-index.json` Microsoftu (stan na 2026-11-01) .NET 8 i 9 mają koniec wsparcia 2026-11-10, a .NET 10 to LTS
  do 2028-11-14, więc 10 nie ma ostrzeżenia. Wersje 8 i 9 zostają na liście, bo runtime instaluje się dlatego, że wymaga go konkretny
  program, a takie programy bywają zbudowane na starszej wersji. Pozycja 10 (2026-11-01, VM Pro i Home, `--install-apps`, `Installed`,
  `--list-install` `installed=true`) ma wpis bez myślnika, więc reguła `match` różni się od 8 i 9.

### Ograniczenia reguł (świadome)

- Visual C++ x64/x86: reguła `Microsoft Visual C++ *Redistributable (x64) - 14.*` (analogicznie `(x86)`) łapie obie zmierzone
  nazwy rodziny 14.x: `… v14 Redistributable (x64) - 14.51.36247` (pomiar winget, Pro) i `… 2015-2022 Redistributable (x64) - 14.51.36231`
  (seria CLI, Home), obie dają „Zainstalowana”. Nie łapie 2013 (` - 12.`), 2012 (` - 11.`), 2010 (`… 2010  x64 Redistributable - 10.`)
  ani składników `… X64 Minimum/Additional Runtime - 14.…` (testy negatywne na nazwach syntetycznych). Inne wydanie 14.x
  z jeszcze inną nazwą wpisu nie dostanie statusu; wtedy winget albo zwróci „Już zainstalowane”, albo – jak na Home w serii CLI –
  doinstaluje wersję v14 obok starszej (kod 0, `Installed`), więc nic się nie psuje.
- Adobe: `Adobe Acrobat*` / `Adobe` pasuje też do płatnego Acrobata. Od wersji 64-bit Reader i Acrobat to jeden instalator
  z tym samym wpisem (`Adobe Acrobat (64-bit)`), więc status „Zainstalowana” jest wtedy prawdziwy.
- ONLYOFFICE: `ONLYOFFICE *` / `Ascensio System SIA` złapie też inny produkt tego wydawcy, jeśli jego nazwa zaczyna się od
  „ONLYOFFICE ” (takiego wpisu nie mierzono).
- CrystalDiskInfo i CrystalDiskMark: reguły `CrystalDiskInfo *` i `CrystalDiskMark *` złapią też wydania Shizuku i Kurei Kei tego
  samego wydawcy, jeśli ich nazwa zaczyna się tak samo (nie mierzono).
- HandBrake: `HandBrake *` bez wydawcy, bo program go nie zapisuje.
- GIMP `3.*` i Temurin `21.*`: inna główna wersja programu nie daje statusu tej pozycji.
- Zoom (`Zoom`) i TeamViewer (`TeamViewer`): wydawca i nazwa dokładnie z pomiaru. Starsze wydania z innym wpisem nie dostaną
  statusu, a winget i tak zwróci „Już zainstalowane”.

## Odrzucone (z powodem)

| `wingetId` | Powód | Dowód |
|---|---|---|
| `Spotify.Spotify` | instalator nie działa z konta administratora: `0x8A150056` „The installer cannot be run from an administrator context.” | spike 2026-10-24 (Pro); `show` = 0 (pakiet jest w źródle) |
| `RustDesk.RustDesk` | brak w źródle `winget`; zamiast tego `install.rustdesk` z GitHuba | `show` = `0x8A150014` na Home i Pro; GitHub API: brak `manifests/r/RustDesk/RustDesk` (404, 2026-10-24) |
| `Microsoft.DirectX` | założenie: brak wpisu Uninstall. Pomiar: instalator jest dziś pakietem **MSIX** (`UAPSignedBinary_Microsoft.DirectX.x64.appx`) i nie był instalowany, więc status i odczyt zwrotny są niepotwierdzone | `show` = 0, `Installer Type: msix` |
| `Microsoft.Teams` | jest już na świeżym 26H2 (AppX `MSTeams`). Winget zwraca `0x8A150061`, a instalacji MSIX przez winget nie potwierdzono. Strona „Aplikacje” sugeruje Teams do usunięcia, więc pozycja na liście instalacji wprowadzałaby w błąd | `show` = 0, `install` = `0x8A150061` (Pro) |
| `Cyanfish.NAPS2` | po aktualizacji App Installera winget instaluje go jako pakiet **MSIX** bez wpisu Uninstall, więc reguła `displayName` go nie widzi i program pokazałby instalację jako niepotwierdzoną. Wróci z regułą, która obejmie też MSIX | pomiar 2026-12-28: winget 1.11.510 = wpis `NAPS2` / `NAPS2 Software` (Home i Pro); po aktualizacji App Installera w trakcie serii na Home kod 0, bez wpisu, AppX `NAPS2Software.NAPS2-NotAnotherPDFScanner` 8.6.1.0 |
| `Blizzard.BattleNet` | manifest wymaga podania folderu instalacji (`InstallLocationRequired: true`), a program nie podaje `--location` | manifest 2.0.0.4232, odczyt 2026-12-27; bez instalacji na VM |
| `AIMP.AIMP` | w `winget-pkgs` jest tylko wersja 5.10.2418 z 2023-01-04 – manifest nie jest aktualizowany | manifest, odczyt 2026-12-27; bez instalacji na VM |
| `Rufus.Rufus` | program przenośny (typ `portable`): bez wpisu Uninstall nie ma statusu „Zainstalowana” ani odczytu zwrotnego | manifest 4.16, odczyt 2026-12-27; bez instalacji na VM |
| `Ventoy.Ventoy` | jak Rufus (program przenośny w zip) | manifest 1.1.18, odczyt 2026-12-27; bez instalacji na VM |
| `Microsoft.Sysinternals.Autoruns` | jak Rufus (program przenośny w zip) | manifest 14.31, odczyt 2026-12-27; bez instalacji na VM |
| `Microsoft.Sysinternals.ProcessExplorer` | jak Rufus (program przenośny w zip) | manifest 17.21, odczyt 2026-12-27; bez instalacji na VM |

Poza listą świadomie: sterowniki kart graficznych, Microsoft Edge, pakiety ze Sklepu (`msstore`).

## Wyszukiwanie: kandydat spoza listy

PuTTY był kandydatem spoza listy w pomiarze 2026-10-24; od 2026-12-28 jest na liście (`install.putty`), a `winget:PuTTY.PuTTY`
bierze jego wpis. Wynik z tamtego pomiaru: `winget:PuTTY.PuTTY` (`search --query putty`, pierwszy wiersz). Instalacja zmierzona na Home i Pro: kod 0, wpis HKLM
`PuTTY release 0.85 (64-bit)` / `Simon Tatham`, `list --id --exact` = 0. W przebiegu CLI na Home
`--install-apps winget:PuTTY.PuTTY` = `Installed` (odczyt zwrotny `winget list --id --exact`), wpis HKLM jak wyżej.

## Strona „Instalacja” (UI po poprawkach 2026-10-25)

- Lista kategorii: „Wszystkie” (wybierana przy każdym wejściu), „Zaznaczone (N)” (także 0), potem kategorie z tego pliku w kolejności `InstallCategory`. Grupy „Wyniki wyszukiwania” już nie ma.
- Jedno pole „Szukaj aplikacji, np. VLC” filtruje listę na żywo (`InstallSearch`: tytuł, `summary`, `wingetId`, repo GitHub; zapytanie i tekst składane bez spacji, „-”, „.”, „_”, więc „7zip” znajduje „7-Zip”). Wynik: sekcja „Z listy (N)” z nagłówkami kategorii. Winget rusza dopiero po Enterze albo „Szukaj też w winget” i dokłada sekcję „W winget (N)” (pakiety spoza listy, z notatką, że nie były sprawdzane na VM). Wynik winget z Id pozycji listy (także `RustDesk.RustDesk` → `install.rustdesk`) nie jest osobnym pakietem – notatka „jest na liście – wyżej”.
- Klik kategorii czyści pole. Zaznaczenie przetrwa zmianę kategorii, tekstu i nowe wyszukiwanie; „Zaznaczone” pokazuje pozycje listy i wyniki winget razem.
- Lista jest płaska: wiersze aplikacji przeplecione niefokusowalnymi liniami (nagłówki, notatki, komunikaty).
- Historia zmian pokazuje wpis instalacji z ikoną rodzaju, drugą linią „Instalacja aplikacji” i krótkim powodem porażki z `JournalEvent.Reason` („Nie zainstalowano – brak połączenia z internetem”). Kody `0x800704C7` (instalator przerwany, możliwy antywirus) i `0x800700E1`/`0x800700E2` (antywirus zablokował instalator) mają własne teksty; przy pozycji listy z widocznym programem obejmuje je ta sama reguła (`NotConfirmed`).
