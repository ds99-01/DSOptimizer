# panels.sound – Dźwięk

## Werdykt 26H2
Jest w programie jako panel systemowy, ryzyko: bezpieczne. W VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Dźwięk”, a nie Ustawienia. Okno potwierdzają pomiar na VM i kliknięcie w programie (Pro, angielski Windows); wyniku wcześniejszej ręcznej próby przez Win+R nie ustalono.

## Co zmienia
Nic: `kind=panel` otwiera okno i nie zapisuje ani rejestru, ani usług, ani plików. Pole `launch`: `file` = `control.exe`, `arguments` = `/name Microsoft.Sound`.
Launcher uruchamia przez CreateProcess `C:\Windows\System32\control.exe /name Microsoft.Sound` (plik tylko z System32, nigdy z katalogu bieżącego ani `PATH`), poza Job Objectem skryptów i bez czekania na okno.

Odrzucone warianty:
- `mmsys.cpl` (WinUtil): w VM to samo okno; wybrano nazwę kanoniczną MS.

## Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelSound = „Sound Settings”, `InvokeScript`: `mmsys.cpl`. Wskazówka co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names – MS „Canonical Names of Control Panel Items”: `Microsoft.Sound` (`mmsys.cpl,-300`).
- Odczyt na VM 26H2 (build 26300.9457), Home i Pro, 2026-10-19: Okno „Dźwięk” (`#32770`) w `rundll32.exe` (podniesionym); `control.exe` kończy się kodem 1 mimo otwartego okna. Wyniku ręcznej próby przez Win+R nie ustalono (sekcja „Test VM”).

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
- Test automatyczny, 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Po uruchomieniu pozycji działał `rundll32.exe` z `mmsys.cpl` w linii poleceń. To dowód startu procesu, nie okna.
- Osobny pomiar w sesji zalogowanego użytkownika, 2026-10-19 (polski Windows): polecenie otworzyło okno „Dźwięk”, tak samo na Home i Pro.
- Ręczna próba przez Win+R, 2026-10-19 (Pro): wyniku `mmsys.cpl` nie ustalono, pozycję pominięto. Ta próba nie potwierdza ani nie obala działania pozycji, więc okno „Dźwięk” potwierdzają osobny pomiar i kliknięcie w programie.
- Kliknięcie w programie, 2026-12-30 (Pro, angielski Windows, build 26300.10251; mysz sterowana skryptem, sesja zalogowanego użytkownika): otworzyło się okno „Sound” (`rundll32.exe`).

Automatyczny test potwierdził, że program uruchamia właściwe polecenie, a osobny pomiar i kliknięcie w programie, że okno się otwiera. Nie sprawdzono kliknięcia tej pozycji w programie na Home ani na polskim Windows.
