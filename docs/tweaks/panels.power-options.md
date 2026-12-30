# panels.power-options – Opcje zasilania

## Werdykt 26H2
Jest w programie jako panel systemowy, ryzyko: bezpieczne. W VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Opcje zasilania”, a nie Ustawienia. Pozycja tylko uruchamia program i niczego nie zmienia.

## Co zmienia
Nic: `kind=panel` otwiera okno i nie zapisuje ani rejestru, ani usług, ani plików. Pole `launch`: `file` = `control.exe`, `arguments` = `/name Microsoft.PowerOptions`.
Launcher uruchamia przez CreateProcess `C:\Windows\System32\control.exe /name Microsoft.PowerOptions` (plik tylko z System32, nigdy z katalogu bieżącego ani `PATH`), poza Job Objectem skryptów i bez czekania na okno.

Odrzucone warianty:
- `powercfg.cpl` (WinUtil) i `control.exe powercfg.cpl` (poprzednia wersja programu): w VM to samo okno „Opcje zasilania”; wybrano nazwę kanoniczną MS.

## Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelPower = „Power Panel”, `InvokeScript`: `powercfg.cpl`. Wskazówka co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items – MS „Executing Control Panel Items”: „control.exe /name *canonicalName*”.
- https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names – MS „Canonical Names of Control Panel Items”: `Microsoft.PowerOptions` (`powercpl.dll`, `{025A5937-A6BE-4686-A844-36FE4BEC8B6D}`).
- Odczyt na VM 26H2 (build 26300.9457), Home i Pro, 2026-10-19: Okno „Opcje zasilania” (`CabinetWClass`) w `explorer.exe` użytkownika (`/factory`); `control.exe` kończy się kodem 1 mimo otwartego okna.

## Wartości domyślne na świeżym 26H2
Nie dotyczy: pozycja nie czyta ani nie zapisuje ustawień. Stan systemu po uruchomieniu to tylko proces okna (odczyt VM, 2026-10-19, wyżej).

## Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; program nie sprawdza, czy okno się pokazało.

## Ryzyka i ostrzeżenia
- `risk=safe`: pozycja niczego nie zmienia w systemie; okno zamykasz sam (DSOptimizer nie czeka na nie i go nie zamyka).
- Pozycja nie tworzy ani nie zmienia planów zasilania. Opis w poprzedniej wersji programu obiecywał plan „Ultimate Performance” – ta pozycja tego nie robi.
- Okno sprawdzono na polskim i angielskim Windows; przy innych ustawieniach regionalnych tytuł może się różnić.
- Nie sprawdzono na VM, jak ten panel działa, gdy DSOptimizer jest uruchomiony z innego konta administratora niż konto zalogowanego użytkownika (`control.exe` i `explorer.exe` same używają asocjacji i COM w procesie z uprawnieniami administratora; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro:
- Test automatyczny, 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Po uruchomieniu pozycji działał `control.exe` z `Microsoft.PowerOptions` w linii poleceń. To dowód startu procesu, nie okna.
- Osobny pomiar w sesji zalogowanego użytkownika, 2026-10-19 (polski Windows): polecenie otworzyło okno „Opcje zasilania”, tak samo na Home i Pro.
- Ręczna próba przez Win+R, 2026-10-19 (Pro): `powercfg.cpl` i `control.exe /name Microsoft.PowerOptions` otwierają klasyczne okno. Program używa tylko drugiego z tych poleceń.
- Kliknięcie w programie, 2026-12-30 (Pro, angielski Windows, build 26300.10251; mysz sterowana skryptem, sesja zalogowanego użytkownika): otworzyło się okno „Power Options” (`explorer.exe`).

Automatyczny test potwierdził, że program uruchamia właściwe polecenie, a osobny pomiar i kliknięcie w programie, że okno się otwiera. Nie sprawdzono kliknięcia tej pozycji w programie na Home ani na polskim Windows.
