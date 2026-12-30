# tools.winutil – Otwórz WinUtil (Chris Titus)

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: ostrożnie. Pozycja pobiera oficjalny `winutil.ps1` z najnowszego stabilnego wydania na GitHubie, sprawdza SHA256 i otwiera go w osobnym oknie PowerShell. Niczego więcej nie robi; użytkownik nie musi sam szukać polecenia, które uruchamia WinUtil. To cudzy kod z internetu uruchamiany jako admin, którego treści DSOptimizer nie ocenia.

To **drugi wyjątek** od zasady „program sam niczego nie pobiera” (pierwszy: RustDesk z GitHuba). Zakres: jeden plik (`winutil.ps1`), jedno repo (`ChrisTitusTech/winutil`), jedno źródło (`releases/latest`).

## Co zmienia
Samo DSOptimizer nic w systemie nie zmienia poza plikiem skryptu w folderze pobrań:
1. `GET https://api.github.com/repos/ChrisTitusTech/winutil/releases/latest` (limit 15 s).
2. Sprawdzenie wydania: nie `prerelease` ani `draft`, tag z cyfr (`26.10.07`), dokładnie jeden plik `winutil.ps1`, najwyżej 5 MB, z polem `digest` `sha256:` (bez niego = odmowa).
3. Sprawdzenie adresu: https, host `github.com`, ścieżka dokładnie `/ChrisTitusTech/winutil/releases/download/<tag>/winutil.ps1`.
4. Pobranie do `%ProgramData%\DSOptimizer\downloads\<guid>.ps1`: przekierowania tylko na `release-assets.githubusercontent.com`/`objects.githubusercontent.com` przez https, limit 5 MB i 2 min.
5. SHA256 pliku na dysku, liczony tuż przed startem, musi być równy `digest` z API (różnica = plik usunięty, nic nie startuje).
6. `powershell.exe -NoExit -NoProfile -ExecutionPolicy RemoteSigned -File "<plik>"` w osobnym oknie, z uprawnieniami administratora odziedziczonymi po DSOptimizerze. DSOptimizer nie czeka na zamknięcie tego okna.

Po każdej porażce plik jest usuwany. Po starcie zostaje (PowerShell go czyta) i znika przy kolejnym pobraniu (WinUtil albo RustDesk), gdy ma ponad 24 h; bez kolejnego pobrania plik zostaje. Log programu zapisuje tag, ścieżkę, rozmiar i SHA256.

Wyniki: sukces „Otwarto okno WinUtil <tag> (plik z wydania GitHuba, SHA256 zgodny).” Każda porażka to `Failed` z powodem, np. „Nie wykonano – brak połączenia z GitHubem.”, „Nie wykonano – GitHub chwilowo odmawia (limit zapytań).” albo „Nie wykonano – pobrany plik nie przeszedł sprawdzenia.”

Co zmieni WinUtil, zależy od wydania i od tego, co klikniesz w jego oknie; pozycja tego nie obiecuje.
Nie używamy: `-EncodedCommand`, gałęzi deweloperskiej ani wariantu z presetem (`-Preset`). Kod WinUtil nie jest w repo.

## Źródła
- Wydania WinUtil na GitHubie: https://github.com/ChrisTitusTech/winutil/releases (API `releases/latest`); w dniu pomiaru (2026-10-26) tag `26.10.07`, `winutil.ps1` 927 798 B, pole `digest` z SHA256, plik bez podpisu Authenticode (`Get-AuthenticodeSignature` = `NotSigned`), więc podpisu nie weryfikujemy – zostaje SHA256 z API.
- README WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/README.md), sekcja „Quick Start”: „WinUtil must be run as Administrator because it performs system-wide changes.” Dawne polecenie z README (`irm … | iex`) zastąpione plikiem z wydania.
- Licencja WinUtil: MIT, „Copyright (c) 2022 CT Tech Group LLC”. Nie kopiujemy kodu, więc bez wpisu w `THIRD_PARTY_NOTICES.md`.
- Poprzednia, niepubliczna wersja: `tool_winutil`; jej porada „Unikaj zakładki 'Tweaks' na LTSC!” nie ma źródła, więc nie jest przeniesiona.
- Pomiar na VM (2026-10-26, Home i Pro z siecią i aktualnymi sygnaturami Defendera 1.461.204.0). Plik `winutil.ps1` z wydania (SHA256 = `digest`, `-ExecutionPolicy RemoteSigned -File`) otwiera okno „WinUtil 26.10.07” z GUI na obu edycjach, zero detekcji Defendera. Dawne `irm … | iex` też nie było blokowane w tych warunkach; zmiana zostaje, bo usuwa wzorzec łapany przez skanery i daje uczciwy komunikat bez sieci.

## Wartości domyślne na świeżym 26H2
Nie dotyczy: pozycja nie czyta ani nie zapisuje ustawień. Stan systemu po uruchomieniu to proces okna PowerShell i plik `<guid>.ps1` w `%ProgramData%\DSOptimizer\downloads` (folderu na czystej VM nie ma; powstaje przy pierwszym pobraniu).

## Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia. `Executed` oznacza, że plik przeszedł sprawdzenie i proces PowerShell wystartował; skutku WinUtil DSOptimizer nie sprawdza i nie cofa.

## Ryzyka i ostrzeżenia
- Ostrzeżenia w katalogu (sens pierwszego: uruchamiasz cudzy kod z internetu jako admin): „Uruchamiasz cudzy kod z internetu jako admin – DSOptimizer nie sprawdza treści skryptu.” oraz „DSOptimizer nie śledzi i nie cofa zmian zrobionych w oknie WinUtil.”
- Uwaga w katalogu: „Potrzebny internet: za każdym razem pobiera najnowsze wydanie z GitHuba.”
- DSOptimizer nie sprawdza treści – SHA256 potwierdza tylko zgodność z wydaniem GitHuba, nie bezpieczeństwo kodu; każde nowe wydanie może działać inaczej.
- Wymaga sieci; bez niej nic się nie otwiera.
- Bez presetów i bez gałęzi deweloperskiej. Zmiany robione w oknie WinUtil nie są cofane przez DSOptimizer.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro, bez sieci: 2026-10-26 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Przypadek `tools-winutil-offline`: `Failed` z kodem 1 i komunikatem „brak połączenia z GitHubem”; nie otworzyło się okno PowerShell i nie został żaden plik w `downloads`.
- Skutek z siecią (`tools-winutil-effect`): **Skipped**, bo zwykły przebieg jest bez sieci. Osobny test z siecią, 2026-10-26, Home i Pro: ta pozycja uruchomiona z wiersza poleceń programu dała `Executed` i otworzyła okno „WinUtil 26.10.07”.
