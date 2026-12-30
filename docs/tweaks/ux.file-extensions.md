# ux.file-extensions – Pokazuj rozszerzenia nazw plików

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Na Windows 11 26H2 (Home i Pro) jedna wartość rejestru daje widoczny skutek (sekcja „Obserwacja skutku”). Pozycja jest ręczna: `suggested=false`.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`, wartość `HideFileExt`, **DWord**, ustawiana na `0` (`0` pokazuje rozszerzenia, `1` ukrywa); `scope=user`, czyli ustawienie zalogowanego użytkownika.
- Rozszerzenie to końcówka nazwy po kropce. Pokazuje typ pliku, a Windows wybiera po niej program do otwarcia pliku.

## Źródła
- Definicja w Opcjach folderów Windows: `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Folder\HideFileExt` (`0` pokazuje, `1` ukrywa, domyślnie `1`), odczyt 2026-12-30, build 26300.10251.
- https://support.microsoft.com/en-us/windows/experience/fileexplorer/file-explorer-in-windows – Microsoft, dostęp 2026-12-30: pokazywanie rozszerzeń w Eksploratorze; bez nazwy wartości rejestru.
- https://support.microsoft.com/en-us/windows/experience/storage-filemanagement/common-file-name-extensions-in-windows – Microsoft, dostęp 2026-12-30: do czego służy rozszerzenie nazwy pliku.
- https://attack.mitre.org/techniques/T1036/007/ – MITRE ATT&CK, dostęp 2026-12-30: podwójne rozszerzenia (program udający dokument) i zalecenie, żeby wyłączyć ukrywanie rozszerzeń.
- https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-common – Microsoft, dostęp 2026-12-30: ustawienia Eksploratora wśród danych, które obejmuje kopia zapasowa Windows; bez nazw wartości rejestru.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, stan z 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, stan z 2026-12-29) i unattend-generator (https://github.com/cschneegans/unattend-generator): ta sama nazwa wartości i typ. Wskazówka, nie dowód skutku.
- Test na Windows 11 Pro 26H2 (build 26300.9457) po angielsku i po polsku, 2026-11-12 i 2026-11-13: wartość zapisana skryptem w działającej sesji, skutek na zrzutach ekranu bez ponownego uruchamiania Eksploratora.

## Wartości domyślne na świeżym 26H2
Odczyt 2026-12-30 na koncie użytym do pomiaru i na nowym koncie ok. 2 minuty po pierwszym zalogowaniu, build 26300.10251, Home (polski) i Pro (angielski), tak samo na obu: `HideFileExt` = **DWORD 1**.

## Detekcja i undo
- Detekcja: `HideFileExt` = DWORD 0 -> `Applied`; brak wartości, inna wartość albo inny typ -> `NotApplied`.
- Undo przywraca stan sprzed pierwszej zmiany z historii zmian programu (brak wartości = usunięcie). Gdy wpisu nie ma, bo ustawienie było już takie wcześniej, program zapisuje wartość domyślną Windows (`original` = `1`) i ostrzega, że stanu sprzed zmiany nie zna.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`.
- Ostrzeżenie w katalogu: „Przy zmianie nazwy zostaw końcówkę po kropce; bez niej Windows nie wie, którym programem otworzyć plik.”
- Uwaga w katalogu: „Pulpit i otwarte okna folderów pokażą zmianę po naciśnięciu F5.”
- Nie sprawdzono, czy na koncie Microsoft synchronizacja albo przywrócenie kopii zapasowej Windows przenosi to ustawienie z innego komputera.
- Nie sprawdzono na Windows 11 24H2 i 25H2.

## Test VM
Windows 11 26H2 (build 26300.10251), Home (polski) i Pro (angielski), 2026-12-30: **Passed**. Program zapisał wartość i wykrył `Applied`, a cofnięcie przywróciło stan startowy, celowo inny niż domyślny w Windows. Konto administratora zostało bez zmian. Skutek na ekranie po zastosowaniu przez program: nowe okno folderu pokazało zmianę od razu, a pulpit po restarcie Eksploratora; po cofnięciu widok wrócił. Nie sprawdzono dla tej pozycji, czy po ręcznej zmianie w Windows pojawia się baner o zmienionych ustawieniach; sprawdzono to tylko przy `ux.taskbar-left` na Pro. Wartości w sekcji „Obserwacja skutku” zapisywał i cofał skrypt.

## Obserwacja skutku
- **Home** (polski Windows) i **Pro** (angielski Windows), 2026-12-30, build 26300.10251. Metoda: nazwy plików w oknie folderu z drzewa dostępności, zrzuty pulpitu.
- Wynik na obu taki sam: nowe okno folderu pokazuje `zwykly.txt` zamiast `zwykly` w ciągu kilku sekund od zapisu, bez ponownego uruchamiania Eksploratora. Pulpit i okno otwarte wcześniej pokazują zmianę po naciśnięciu F5.
- Ustawienie zostało po restarcie Eksploratora, ponownym zalogowaniu, restarcie komputera i 15 minutach pracy z siecią. Po cofnięciu rozszerzenie znowu jest ukryte: w nowym oknie od razu, w otwartym wcześniej i na pulpicie po F5.
