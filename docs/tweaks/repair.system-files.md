# repair.system-files – Sprawdź i napraw pliki systemowe

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: bezpieczne (kategoria „Naprawy”, długa naprawa z oknem postępu). `DISM /Online /Cleanup-Image /RestoreHealth`, a po nim `sfc /scannow` – kolejność z dokumentacji MS. Na zdrowej VM 26H2 Home i Pro oba narzędzia kończą się kodem 0, a wynik da się uczciwie odczytać z `CBS.log` (zmierzone). Werdykty „naprawiono”, „nie udało się naprawić części plików” i „naprawa czeka na restart” są **niezmierzone** (bez celowego uszkadzania plików chronionych na VM) i opierają się na dokumentacji MS.

## Co zmienia
Program uruchamia kolejno dwa narzędzia Windows i czyta ich wynik:
1. Gdy działa już proces `dism`, `sfc` albo `cleanmgr`, odmawia (`Refused`): „Poprzednia operacja serwisowania jeszcze trwa – spróbuj za chwilę.” Nic nie startuje.
2. Krok 1 z 2 „DISM”: `%SystemRoot%\System32\dism.exe /Online /Cleanup-Image /RestoreHealth`, limit czekania 45 min. Program nigdy nie przerywa narzędzia siłą, a postęp w oknie bierze z procentów w wyjściu narzędzi.
3. Werdykt DISM z kodu wyjścia i części pliku `%SystemRoot%\Logs\CBS\CBS.log` z tego przebiegu: kod 0 i `Total Detected Corruption` = 0 → zdrowy; > 0 i wszystko naprawione → naprawiony; mniej naprawionych → błąd; kod 0 bez bloku podsumowania → „zdrowy albo naprawiony”. Kod 3010 → restart. `0x800F081F`, `0x800F0906` → „nie znaleziono plików do naprawy – potrzebny internet (Windows Update) albo nośnik instalacyjny”. `0x800F0907` → „zasady tego komputera nie pozwalają pobrać plików do naprawy z Windows Update. Zapytaj administratora”. Inny kod (także `0x800F0950`) → błąd z kodem i ścieżką `%SystemRoot%\Logs\DISM\dism.log`. Po porażce DISM SFC i tak startuje.
4. Między krokami „Zatrzymaj” = wynik z samym DISM i linią „SFC pominięty – zatrzymano.” (`NotConfirmed`, a po porażce DISM `Failed`; nigdy `Executed`).
5. Krok 2 z 2 „SFC”: `%SystemRoot%\System32\sfc.exe /scannow`, limit czekania 45 min. Przed i po SFC program czyta klucz `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending`.
6. Werdykt SFC ze znaczników `[SR]` w `CBS.log` z tego przebiegu: `Cannot repair member file` → nie wszystko naprawiono; `Repairing corrupted file … from store` / `Repaired file … by copying from backup` → naprawiono; ślad naprawy (te znaczniki albo `[SR] Repairing N components` z N > 0) razem z nowym kluczem `RebootPending` → naprawa po restarcie; `[SR] Verify complete` bez śladu naprawy i kod 0 → brak naruszeń; reszta (brak znaczników, kod ≠ 0) → niejednoznaczne.
7. Wynik zbiorczy: `Executed` tylko, gdy DISM jest zdrowy, naprawiony albo czeka na restart, a SFC nie znalazł naruszeń, naprawił je albo dokończy naprawę po restarcie. Błąd DISM, brak źródła albo SFC „nie wszystko” → `Failed`. SFC niejednoznaczne → `NotConfirmed` ze ścieżką `CBS.log`. Kod 3010 z DISM albo naprawa SFC po restarcie = wynik z wymaganym restartem.
8. Limit czasu: DISM po 45 min → `NotConfirmed` „DISM nadal działa w tle po 45 min – program przestał czekać. Wynik sprawdzisz w %SystemRoot%\Logs\DISM\dism.log.”, a SFC nie startuje. SFC po 45 min → `NotConfirmed` ze ścieżką `CBS.log`. Narzędzie pracuje dalej w tle, a kolejna długa naprawa dostaje `Refused`.

## Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457, pl-PL), 2026-10-22: DISM i SFC, kody wyjścia, czas, trwająca operacja serwisowania.
- DISM, kolejność DISM → SFC i komunikaty SFC: https://support.microsoft.com/en-us/topic/use-the-system-file-checker-tool-to-repair-missing-or-corrupted-system-files-79aa86cb-ca52-166a-92a3-966e85d4094e (dostęp 2026-10-22, MS Support).
- Blok podsumowania `CBS.log` i kody braku źródła: https://learn.microsoft.com/en-us/troubleshoot/windows-server/installing-updates-features-roles/fix-windows-update-errors (KB 947821), https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/configure-a-windows-repair-source (dostęp 2026-10-22, MS Learn).
- Kod `0x800F0907` (zasada zabrania pobierania z Windows Update): https://learn.microsoft.com/en-us/troubleshoot/windows-client/application-management/dotnet-framework-35-installation-error (KB 2734782, dostęp 2026-12-28, MS Learn).
- Znaczniki `[SR]`: https://learn.microsoft.com/en-us/troubleshoot/windows-client/deployment/analyze-sfc-program-log-file-entries (KB 928228, dostęp 2026-10-22, MS Learn).

## Wartości domyślne na świeżym 26H2
Magazyn składników zdrowy (`Total Detected Corruption: 0`), SFC bez naruszeń, klucz `RebootPending` brak – odczyt 2026-10-22, Home i Pro. Procesy `dism`, `sfc`, `cleanmgr` nie działają na bezczynnej VM.

## Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia. Skutek potwierdzają kody wyjścia oraz część `CBS.log` z tego przebiegu (blok podsumowania DISM i znaczniki `[SR]` SFC); bez nich wynik to `NotConfirmed`, nigdy „wykonano”. Naprawy plików systemowych nie da się cofnąć – przywracają stan z magazynu składników.

## Ryzyka i ostrzeżenia
- `risk=safe`: DISM i SFC naprawiają wyłącznie z magazynu składników i (DISM) Windows Update; ustawień nie zmieniają. Na zdrowym systemie tylko potwierdzają, że pliki są w porządku.
- Czas: zwykle 2–3 min na VM, z aktywnym Windows Update DISM ok. 10 min, z realnym uszkodzeniem dłużej (niezmierzone). Limit czekania 45 min na narzędzie; po nim narzędzie pracuje dalej w tle.
- „Zatrzymaj” działa tylko między krokami.
- Bez internetu DISM może zgłosić brak plików źródłowych (niezmierzone – zdrowy magazyn nie sięga po źródło).
- Znane ograniczenie: program nie wykrywa instalacji aktualizacji przez Windows Update (`TiWorker` wykluczony – fałszywe alarmy); drugie narzędzie serwisowania w takiej sytuacji czeka na koniec pierwszego (na VM drugi DISM i SFC czekały do końca pierwszego), więc naprawa trwa dłużej, ale nie psuje się.
- Zamknięcie programu po limicie czasu nie przerywa DISM ani SFC (zmierzone – sekcja „Test VM”); niezmierzone: uruchomienie DSOptimizera przez cudzy program w Job Objekcie z `KILL_ON_JOB_CLOSE`.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-23 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-23: `Executed`, kod 0, bez restartu; Home 146,5 s (DISM 87 s, SFC 60 s), Pro 149 s (DISM 85 s, SFC 63 s). Komunikat na obu: „DISM: magazyn składników jest zdrowy – nie wykryto uszkodzeń.” i „SFC: nie znaleziono naruszeń integralności plików systemowych.” Niezależny odczyt potwierdził blok podsumowania DISM i znaczniki `[SR]` z tego przebiegu w `CBS.log` oraz to, że `dism.exe` i `sfc.exe` już nie działały.
- Limit czekania (osobny pomiar, 2026-10-23, Home i Pro): po limicie program kończy się wynikiem `NotConfirmed` (kod 4), a DISM i SFC pracują dalej i kończą się kodem 0 z pełnym wynikiem w `CBS.log`.

## Obserwacja skutku
Metoda: uruchomienie obu narzędzi tak jak w programie, zapis ich wyjścia i nowych linii `CBS.log` i `dism.log`, odczyt procesów co 5 s.
- **Home** (build 26300.9457), 2026-10-22: DISM `/RestoreHealth` bez sieci kod 0 w 74,5 s, `CBS.log`: `Total Detected Corruption: 0`, `Operation result: 0x0`; SFC `/scannow` kod 0 w 52,4 s, „Windows Resource Protection did not find any integrity violations.”, bez znaczników naprawy (`Repairing 0 components`). Restart nie jest potrzebny (`RebootPending` brak).
- **Pro** (build 26300.9457), 2026-10-22: DISM kod 0 w 72,1 s, ten sam blok podsumowania; SFC kod 0 w 53,9 s, te same znaczniki.
- Naprawa uszkodzonego pliku, „nie udało się naprawić” i „naprawa czeka na restart”: **niezmierzone** – znaczniki z KB 928228, kody z KB 947821.
