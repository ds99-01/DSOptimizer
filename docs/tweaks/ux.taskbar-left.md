# ux.taskbar-left – Wyrównaj ikony na pasku zadań do lewej

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Na Windows 11 26H2 (Home i Pro) jedna wartość rejestru daje widoczny skutek (sekcja „Obserwacja skutku”). Pozycja jest ręczna: `suggested=false`. Microsoft podaje nazwę wartości rejestru (sekcja „Źródła”); skutek potwierdza test.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`, wartość `TaskbarAl`, **DWord**, ustawiana na `0` (`0` wyrównuje do lewej, `1` do środka); `scope=user`, czyli ustawienie zalogowanego użytkownika.
- Pozycja zmienia tylko wyrównanie ikon. Przeniesienie całego paska na inną krawędź ekranu to osobna opcja Windows.

## Źródła
- https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-windows-11 – Microsoft, dostęp 2026-12-30: opis ustawień kopii zapasowej Windows podaje wartość `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAl` (0 lewo, 1 środek). Tabela pod spodem wymienia inną nazwę, `SystemSettings_DesktopTaskbar_Al`, i typ REG_SZ; pomiar pokazał w tej wartości DWORD.
- https://support.microsoft.com/en-us/servicing/os/windows-11/2026/08/kb5120998-windows-11-24h2-25h2-update – Microsoft, 2026-08-27, dostęp 2026-12-30: pasek na dowolnej krawędzi ekranu jako osobna opcja, wdrażana stopniowo.
- https://blogs.windows.com/windows-insider/2026/05/15/improving-windows-quality-making-taskbar-and-start-more-personal/ – Microsoft, 2026-05-15, dostęp 2026-12-30: przy pasku z boku ekranu wyrównanie ma opcje góra i środek.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, stan z 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, stan z 2026-12-29) i unattend-generator (https://github.com/cschneegans/unattend-generator): ta sama nazwa wartości i typ. Wskazówka, nie dowód skutku.
- Test na Windows 11 Pro 26H2 (build 26300.9457) po angielsku i po polsku, 2026-11-12 i 2026-11-13: wartość zapisana skryptem w działającej sesji, skutek na zrzutach ekranu bez ponownego uruchamiania Eksploratora.

## Wartości domyślne na świeżym 26H2
Odczyt 2026-12-30 na koncie użytym do pomiaru i na nowym koncie ok. 2 minuty po pierwszym zalogowaniu, build 26300.10251, Home (polski) i Pro (angielski), tak samo na obu: `TaskbarAl` **brak wartości**. Otwarcie Eksploratora i strony paska zadań w Ustawieniach jej nie tworzy.

## Detekcja i undo
- Detekcja: `TaskbarAl` = DWORD 0 -> `Applied`; brak wartości, inna wartość albo inny typ -> `NotApplied`.
- Undo przywraca stan sprzed pierwszej zmiany z historii zmian programu (brak wartości = usunięcie). Gdy wpisu nie ma, bo ustawienie było już takie wcześniej, program usuwa wartość (`original` = `<RemoveEntry>`) i ostrzega, że stanu sprzed zmiany nie zna.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`.
- Ostrzeżeń w katalogu nie ma. Uwaga w katalogu: „Przycisk widżetów przechodzi na prawą stronę paska.”
- Nie sprawdzono, czy na koncie Microsoft synchronizacja albo przywrócenie kopii zapasowej Windows przenosi to ustawienie z innego komputera.
- Nie sprawdzono paska przy bocznej krawędzi ekranu, kilku monitorów ani Windows 11 24H2 i 25H2.

## Test VM
Windows 11 26H2 (build 26300.10251), Home (polski) i Pro (angielski), 2026-12-30: **Passed**. Program zapisał wartość i wykrył `Applied`, a cofnięcie przywróciło stan startowy, celowo inny niż domyślny w Windows. Konto administratora zostało bez zmian. Skutek na ekranie po zastosowaniu przez program był widoczny od razu, po restarcie Eksploratora i po ponownym zalogowaniu, a po cofnięciu widok wrócił. Baner o zmienionych ustawieniach sprawdzono na Pro: po ręcznym powrocie do środka w Ustawieniach program po uruchomieniu pokazał baner, „Cofnij” w „Historii zmian” zamknęło wpis bez błędu, ikony zostały na środku, a przy kolejnym uruchomieniu banera nie było. Na Home nie sprawdzono. Wartości w sekcji „Obserwacja skutku” zapisywał i cofał skrypt.

## Obserwacja skutku
- **Home** (polski Windows) i **Pro** (angielski Windows), 2026-12-30, build 26300.10251. Metoda: przyciski paska zadań i ich położenie z drzewa dostępności, zrzuty ekranu.
- Wynik na obu taki sam: przycisk Start i ikony przechodzą na lewą stronę w ciągu kilku sekund od zapisu, bez ponownego uruchamiania Eksploratora. Przed zmianą otwarcie pięciu programów przesuwało przycisk Start o ok. 40 px, po zmianie stał w miejscu. Przycisk widżetów przeszedł z lewej strony paska na prawą.
- Ustawienie zostało po restarcie Eksploratora, ponownym zalogowaniu, restarcie komputera i 15 minutach pracy z siecią. Po cofnięciu ikony wracają na środek.
