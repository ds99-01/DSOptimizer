# ux.explorer-this-pc – Otwieraj Eksplorator na „Ten komputer”

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Na Windows 11 26H2 (Home i Pro) jedna wartość rejestru daje widoczny skutek (sekcja „Obserwacja skutku”). Pozycja jest ręczna: `suggested=false`. Microsoft opisuje samą opcję, ale nie podaje nazwy wartości rejestru; potwierdza ją test.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`, wartość `LaunchTo`, **DWord**, ustawiana na `1` (`1` to „Ten komputer”); `scope=user`, czyli ustawienie zalogowanego użytkownika.
- Inne wartości według Win11Debloat: `2` widok główny, `3` Pobrane, `4` OneDrive. Program ich nie ustawia.

## Źródła
- https://support.microsoft.com/en-us/windows/experience/fileexplorer/file-explorer-in-windows – Microsoft, dostęp 2026-12-30: opcja „Open File Explorer to”; bez nazwy wartości rejestru.
- https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-common – Microsoft, dostęp 2026-12-30: ustawienia Eksploratora wśród danych, które obejmuje kopia zapasowa Windows; bez nazw wartości rejestru.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, stan z 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, stan z 2026-12-29) i unattend-generator (https://github.com/cschneegans/unattend-generator): ta sama nazwa wartości i typ. Wskazówka, nie dowód skutku.
- Test na Windows 11 Pro 26H2 (build 26300.9457) po angielsku i po polsku, 2026-11-12 i 2026-11-13: wartość zapisana skryptem w działającej sesji, skutek na zrzutach ekranu bez ponownego uruchamiania Eksploratora.

## Wartości domyślne na świeżym 26H2
Odczyt 2026-12-30 na koncie użytym do pomiaru i na nowym koncie ok. 2 minuty po pierwszym zalogowaniu, build 26300.10251, Home (polski) i Pro (angielski), tak samo na obu: `LaunchTo` **brak wartości**. Otwarcie Eksploratora i strony paska zadań w Ustawieniach jej nie tworzy.

## Detekcja i undo
- Detekcja: `LaunchTo` = DWORD 1 -> `Applied`; brak wartości, inna wartość albo inny typ -> `NotApplied`.
- Undo przywraca stan sprzed pierwszej zmiany z historii zmian programu (brak wartości = usunięcie). Gdy wpisu nie ma, bo ustawienie było już takie wcześniej, program usuwa wartość (`original` = `<RemoveEntry>`) i ostrzega, że stanu sprzed zmiany nie zna.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`.
- Ostrzeżeń w katalogu nie ma.
- Nie sprawdzono, czy na koncie Microsoft synchronizacja albo przywrócenie kopii zapasowej Windows przenosi to ustawienie z innego komputera.
- Nie sprawdzono na Windows 11 24H2 i 25H2.

## Test VM
Windows 11 26H2 (build 26300.10251), Home (polski) i Pro (angielski), 2026-12-30: **Passed**. Program zapisał wartość i wykrył `Applied`, a cofnięcie przywróciło stan startowy, celowo inny niż domyślny w Windows. Konto administratora zostało bez zmian. Skutek na ekranie po zastosowaniu przez program był widoczny od razu, po restarcie Eksploratora i po ponownym zalogowaniu, a po cofnięciu widok wrócił. Nie sprawdzono dla tej pozycji, czy po ręcznej zmianie w Windows pojawia się baner o zmienionych ustawieniach; sprawdzono to tylko przy `ux.taskbar-left` na Pro. Wartości w sekcji „Obserwacja skutku” zapisywał i cofał skrypt.

## Obserwacja skutku
- **Home** (polski Windows) i **Pro** (angielski Windows), 2026-12-30, build 26300.10251. Metoda: tytuły okien Eksploratora z drzewa dostępności, zrzuty ekranu.
- Wynik na obu taki sam: przed zmianą Win+E, ikona na pasku i nowa karta (Ctrl+T) zaczynały od „Widok główny”, po zapisie wszystkie trzy od „Ten komputer”, bez ponownego uruchamiania Eksploratora.
- Ustawienie zostało po restarcie Eksploratora, ponownym zalogowaniu, restarcie komputera i 15 minutach pracy z siecią. Po cofnięciu Eksplorator znowu zaczyna od „Widok główny”.
