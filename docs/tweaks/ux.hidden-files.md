# ux.hidden-files – Pokazuj ukryte pliki i foldery

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Na Windows 11 26H2 (Home i Pro) jedna wartość rejestru daje widoczny skutek (sekcja „Obserwacja skutku”). Pozycja jest ręczna: `suggested=false`.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`, wartość `Hidden`, **DWord**, ustawiana na `1` (`1` pokazuje ukryte pliki, `2` nie pokazuje); `scope=user`, czyli ustawienie zalogowanego użytkownika.
- Bez zmian zostaje `ShowSuperHidden` w tym samym kluczu, czyli pokazywanie chronionych plików systemowych.
- Ukryte są m.in. foldery AppData i ProgramData. Po zmianie można je otworzyć bez wpisywania ścieżki.

## Źródła
- Definicja w Opcjach folderów Windows: `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Folder\Hidden` (`1` pokazuje, `2` nie pokazuje, domyślnie `2`), odczyt 2026-12-30, build 26300.10251. WinUtil przy cofaniu zapisuje `0`; program tego nie robi, bo w definicji Windows takiej wartości nie ma.
- https://support.microsoft.com/en-us/windows/experience/fileexplorer/file-explorer-in-windows – Microsoft, dostęp 2026-12-30: ukryte elementy w Eksploratorze; bez nazwy wartości rejestru.
- Odczyt atrybutów folderów AppData i ProgramData na Windows 11 Pro (build 26200), 2026-12-30: oba mają atrybut Hidden.
- https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-common – Microsoft, dostęp 2026-12-30: ustawienia Eksploratora wśród danych, które obejmuje kopia zapasowa Windows; bez nazw wartości rejestru.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, stan z 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, stan z 2026-12-29) i unattend-generator (https://github.com/cschneegans/unattend-generator): ta sama nazwa wartości i typ. Wskazówka, nie dowód skutku.
- Test na Windows 11 Pro 26H2 (build 26300.9457) po angielsku i po polsku, 2026-11-12 i 2026-11-13: wartość zapisana skryptem w działającej sesji, skutek na zrzutach ekranu bez ponownego uruchamiania Eksploratora.

## Wartości domyślne na świeżym 26H2
Odczyt 2026-12-30 na koncie użytym do pomiaru i na nowym koncie ok. 2 minuty po pierwszym zalogowaniu, build 26300.10251, Home (polski) i Pro (angielski), tak samo na obu: `Hidden` = **DWORD 2**, `ShowSuperHidden` = **DWORD 0**.

## Detekcja i undo
- Detekcja: `Hidden` = DWORD 1 -> `Applied`; brak wartości, inna wartość albo inny typ -> `NotApplied`.
- Undo przywraca stan sprzed pierwszej zmiany z historii zmian programu (brak wartości = usunięcie). Gdy wpisu nie ma, bo ustawienie było już takie wcześniej, program zapisuje wartość domyślną Windows (`original` = `2`) i ostrzega, że stanu sprzed zmiany nie zna.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`.
- Ostrzeżenie w katalogu: „Nie usuwaj ani nie przenoś ukrytych plików i folderów, których nie znasz. Programy trzymają tam ustawienia.”
- Uwaga w katalogu: „Pulpit i otwarte okna folderów pokażą zmianę po naciśnięciu F5.”
- Nie sprawdzono, czy na koncie Microsoft synchronizacja albo przywrócenie kopii zapasowej Windows przenosi to ustawienie z innego komputera.
- Nie sprawdzono na Windows 11 24H2 i 25H2.

## Test VM
Windows 11 26H2 (build 26300.10251), Home (polski) i Pro (angielski), 2026-12-30: **Passed**. Program zapisał wartość i wykrył `Applied`, a cofnięcie przywróciło stan startowy, celowo inny niż domyślny w Windows. Konto administratora zostało bez zmian. Skutek na ekranie po zastosowaniu przez program: nowe okno folderu pokazało zmianę od razu, a pulpit po restarcie Eksploratora; po cofnięciu widok wrócił. Nie sprawdzono dla tej pozycji, czy po ręcznej zmianie w Windows pojawia się baner o zmienionych ustawieniach; sprawdzono to tylko przy `ux.taskbar-left` na Pro. Wartości w sekcji „Obserwacja skutku” zapisywał i cofał skrypt.

## Obserwacja skutku
- **Home** (polski Windows) i **Pro** (angielski Windows), 2026-12-30, build 26300.10251. Metoda: trzy pliki (zwykły, ukryty, ukryty systemowy) w oknie folderu z drzewa dostępności, zrzuty pulpitu.
- Wynik na obu taki sam: nowe okno folderu pokazuje ukryty plik w ciągu kilku sekund od zapisu, bez ponownego uruchamiania Eksploratora. Pulpit i okno otwarte wcześniej pokazują go po naciśnięciu F5. Ukryty plik systemowy nie pokazał się ani razu, a `ShowSuperHidden` się nie zmieniło.
- Ustawienie zostało po restarcie Eksploratora, ponownym zalogowaniu, restarcie komputera i 15 minutach pracy z siecią. Po cofnięciu ukryty plik znowu znika.
