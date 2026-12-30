# panels.security-maintenance – Zabezpieczenia i konserwacja

## Werdykt 26H2
Jest w programie jako panel systemowy, ryzyko: bezpieczne. W VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Zabezpieczenia i konserwacja”, a nie Ustawienia. Pozycja tylko uruchamia program i niczego nie zmienia.

## Co zmienia
Nic: `kind=panel` otwiera okno i nie zapisuje ani rejestru, ani usług, ani plików. Pole `launch`: `file` = `control.exe`, `arguments` = `wscui.cpl`.
Launcher uruchamia przez CreateProcess `C:\Windows\System32\control.exe wscui.cpl` (plik tylko z System32, nigdy z katalogu bieżącego ani `PATH`), poza Job Objectem skryptów i bez czekania na okno.

Odrzucone warianty:
- `wscui.cpl` przez ShellExecute (WinUtil): to samo okno, ale launcher nie używa ShellExecute. Forma z pełną ścieżką (`control.exe "<System32>\wscui.cpl"`) nie była mierzona – w katalogu jest nazwa pliku jako argument (zmierzona).

## Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelSecurity = „Security and Maintenance”, `InvokeScript`: `wscui.cpl`. Wskazówka co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Microsoft Learn: brak strony z nazwą kanoniczną lub poleceniem dla tej pozycji w Windows 11 (nazwę podaje tylko WinUtil); ogólnie MS potwierdza tylko, że Panel sterowania istnieje dla zgodności, a część ustawień migruje do Ustawień: https://support.microsoft.com/en-us/windows/system-configuration-tools-in-windows-f8a49657-b038-43b8-82d3-28bea0c5666b
- https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names – MS „Canonical Names of Control Panel Items” wymienia dla tego okna tylko Action Center (`Microsoft.ActionCenter`, „Windows 7, Windows 8, Windows 8.1”); nazwy kanonicznej dla Windows 11 nie dokumentuje, dlatego opis opiera się wyłącznie na odczycie z VM.
- Odczyt na VM 26H2 (build 26300.9457), Home i Pro, 2026-10-19 (CreateProcess `control.exe wscui.cpl`): okno „Zabezpieczenia i konserwacja” (`CabinetWClass`) w nowym `explorer.exe /factory` użytkownika; `control.exe` kończy się kodem 1 mimo otwartego okna.

## Wartości domyślne na świeżym 26H2
Nie dotyczy: pozycja nie czyta ani nie zapisuje ustawień. Stan systemu po uruchomieniu to tylko proces okna (odczyt VM, 2026-10-19, wyżej).

## Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; program nie sprawdza, czy okno się pokazało.

## Ryzyka i ostrzeżenia
- `risk=safe`: pozycja niczego nie zmienia w systemie; okno zamykasz sam (DSOptimizer nie czeka na nie i go nie zamyka).
- Okno sprawdzono na polskim i angielskim Windows; przy innych ustawieniach regionalnych tytuł może się różnić.
- Nie sprawdzono na VM, jak ten panel działa, gdy DSOptimizer jest uruchomiony z innego konta administratora niż konto zalogowanego użytkownika (`control.exe` i `explorer.exe` same używają asocjacji i COM w procesie z uprawnieniami administratora; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro:
- Test automatyczny, 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Po uruchomieniu pozycji działał `rundll32.exe` z `wscui.cpl` w linii poleceń. To dowód startu procesu, nie okna.
- Osobny pomiar w sesji zalogowanego użytkownika, 2026-10-19 (polski Windows): polecenie otworzyło okno „Zabezpieczenia i konserwacja”, tak samo na Home i Pro.
- Ręczna próba przez Win+R, 2026-10-19 (Pro): `wscui.cpl` otwiera klasyczne okno. Program używa innego polecenia (`control.exe wscui.cpl`), więc ta próba potwierdza panel, a nie polecenie programu.
- Kliknięcie w programie, 2026-12-30 (Pro, angielski Windows, build 26300.10251; mysz sterowana skryptem, sesja zalogowanego użytkownika): otworzyło się okno „Security and Maintenance” (`explorer.exe`).

Automatyczny test potwierdził, że program uruchamia właściwe polecenie, a osobny pomiar i kliknięcie w programie, że okno się otwiera. Nie sprawdzono kliknięcia tej pozycji w programie na Home ani na polskim Windows.
