# panels.visual-effects – Efekty wizualne (Opcje wydajności)

## Werdykt 26H2
Jest w programie jako panel systemowy, ryzyko: bezpieczne. W VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Opcje wydajności”, a nie Ustawienia. Pozycja tylko uruchamia program i niczego nie zmienia.

## Co zmienia
Nic: `kind=panel` otwiera okno i nie zapisuje ani rejestru, ani usług, ani plików. Pole `launch`: `file` = `SystemPropertiesPerformance.exe`, `arguments` = puste.
Launcher uruchamia przez CreateProcess `C:\Windows\System32\SystemPropertiesPerformance.exe` (plik tylko z System32, nigdy z katalogu bieżącego ani `PATH`), poza Job Objectem skryptów i bez czekania na okno.

Odrzucone warianty:
- `control.exe sysdm.cpl,,3` (poprzednia wersja programu): `control.exe` kończy się kodem 1, a okno należy do `SystemPropertiesAdvanced.exe` (tytuł „Właściwości systemu”, `#32770`) – to jest okno „Właściwości systemu”, nie „Opcje wydajności”. Karta Zaawansowane to wniosek z nazwy procesu (MS nazywa `SystemPropertiesAdvanced.exe` „Advanced system properties”). Efekty wizualne są w tym wariancie o jedno kliknięcie dalej, dlatego wariant odpada dla tej pozycji.

## Źródła
- WinUtil: brak wiersza dla tej pozycji. Poprzednia wersja programu używała `control.exe sysdm.cpl,,3` (odrzucone, patrz wyżej).
- https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items – MS „Executing Control Panel Items” (dostęp 2026-10-19): „Performance: %windir%\system32\SystemPropertiesPerformance.exe”.
- Odczyt na VM 26H2 (build 26300.9457), Home i Pro, 2026-10-19: Okno „Opcje wydajności” z procesu `SystemPropertiesPerformance.exe` (z uprawnieniami administratora). Przełączników efektów automat nie czytał; według oględzin w VM (2026-10-19) w oknie widać „Efekty wizualne”.

## Wartości domyślne na świeżym 26H2
Nie dotyczy: pozycja nie czyta ani nie zapisuje ustawień. Stan systemu po uruchomieniu to tylko proces okna (odczyt VM, 2026-10-19, wyżej).

## Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; program nie sprawdza, czy okno się pokazało.

## Ryzyka i ostrzeżenia
- `risk=safe`: pozycja niczego nie zmienia w systemie; okno zamykasz sam (DSOptimizer nie czeka na nie i go nie zamyka).
- Windows pokazuje naraz tylko jedno z okien „Właściwości systemu” i „Opcje wydajności”. Gdy „Właściwości systemu” są otwarte, okno „Opcje wydajności” się nie pojawia; ten kierunek sprawdzono uruchomieniem wprost, nie z programu. W odwrotnej kolejności, klikniętej w programie, program zgłosił wykonanie, a nowe okno się nie pojawiło; po zamknięciu „Opcji wydajności” okno „Właściwości systemu” otworzyło się normalnie. Zmierzone 2026-12-30 na Pro, angielski Windows, build 26300.10251.
- Okno sprawdzono na polskim i angielskim Windows; przy innych ustawieniach regionalnych tytuł może się różnić.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro:
- Test automatyczny, 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Po uruchomieniu pozycji działał `SystemPropertiesPerformance.exe`. To dowód startu procesu, nie okna.
- Osobny pomiar w sesji zalogowanego użytkownika, 2026-10-19 (polski Windows): polecenie otworzyło okno „Opcje wydajności”, tak samo na Home i Pro.
- Ręczna próba przez Win+R, 2026-10-19 (Pro): `SystemPropertiesPerformance.exe` otwiera okno z zakładką „Efekty wizualne”. Program uruchamia ten plik pełną ścieżką z System32, więc ta próba potwierdza panel, a nie dokładnie polecenie programu.
- Kliknięcie w programie, 2026-12-30 (Pro, angielski Windows, build 26300.10251; mysz sterowana skryptem, sesja zalogowanego użytkownika): otworzyło się okno „Performance Options” (`SystemPropertiesPerformance.exe`).

Automatyczny test potwierdził, że program uruchamia właściwe polecenie, a osobny pomiar i kliknięcie w programie, że okno się otwiera. Nie sprawdzono kliknięcia tej pozycji w programie na Home ani na polskim Windows.
