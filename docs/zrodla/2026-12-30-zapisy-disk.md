# Zapisy z testów: pozycje `disk.*`

Pełne zapisy z testów na VM z 2026-10-18 i 2026-11-05 (Windows 11 26H2, build 26300.9457). Fragmenty są wycięte dosłownie z opisów pozycji
`docs/tweaks/disk.*.md` 2026-12-30, gdy opisy skrócono. Każda sekcja to jedna pozycja, a śródtytuły to sekcje opisu, z których pochodzi tekst.
Aktualny opis pozycji jest w jej pliku w `docs/tweaks`; tutaj są zdania w brzmieniu sprzed skrócenia. Zmieniono tylko opis jednego komputera
spoza testów („jedna maszyna spoza testów”).

## disk.hibernation

### Źródła
- Odczyt jednej maszyny spoza testów (Windows 11 Pro 26200, nie VM), 2026-10-18, tylko do odczytu: `SystemS4` = TRUE, `HiberFilePresent` = FALSE, `HibernateEnabled` = 0, skrypty `detect` i `capture` zwróciły `Applied` / `Disabled`.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro):

### Detekcja i undo
3. W pozostałych przypadkach (`SystemS4` = FALSE, brak pliku, `HibernateEnabled` różne od 0, w tym brak wartości) -> `NotSupported`. Tak powinna zachować się czysta VM (oczekiwane z `powercfg /a` i braku wartości `HibernateEnabled`; `SystemS4` nie było odczytane na VM bezpośrednio; przebieg VM 2026-10-18 (przypadek `DetectOnly`, Home i Pro) zwrócił `NotSupported`, co potwierdza regułę 3 pośrednio).
**Niepewność (MS tego nie opisuje):** dokumentacja MS nie mówi, jak `SystemS4` zachowuje się po `powercfg /h off`, więc reguła 1 nie opiera się na `SystemS4`: stan „wyłączona” to jawne `HibernateEnabled` = 0 i brak pliku. Na jednej maszynie (maszyna spoza testów, hibernacja wyłączona) `SystemS4` pozostaje TRUE, ale to jedna obserwacja, nie gwarancja. Wartość `HibernateEnabled` = 0 bez obsługi sprzętowej (jak na VM po `/h off`) jest raportowana jako `Applied` (hibernacja faktycznie jest wyłączona); dlatego apply najpierw wymaga stanu `NotApplied`. Testy jednostkowe sprawdzają całą macierz, bez prawdziwego polecenia (`DiskCatalogTests`), nie na prawdziwym `powercfg`.

### Ryzyka i ostrzeżenia
- Nie testowano na VM: apply i undo na maszynie z obsługą hibernacji, usunięcie `hiberfil.sys`, skutek dla czasu rozruchu, domyślny typ pliku (full/reduced) i to, czy `on` po `off` przywraca poprzedni typ i rozmiar. Undo włącza hibernację domyślnymi ustawieniami `powercfg /h on`, nie odtwarza `/type` ani `/size` sprzed zmiany.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `disk-hibernation-unsupported`; przypadek `disk-hibernation` pominięty (VM Hyper-V bez obsługi S4 – apply/undo do weryfikacji na sprzęcie). Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba **Passed**. Raporty lokalne, poza repozytorium; w przebiegu `main` testy na VM zaliczyły 140, 0 błędów, 10 pominiętych (Home i Pro identycznie).
- `disk-hibernation-unsupported` (`Flow=DetectOnly`, przebieg `main`): **Passed** na Home i Pro. `detect-before` kod 0, wynik `Success`, stan **`NotSupported`**. To potwierdza przebiegiem regułę 3 detekcji dla czystej VM; `SystemS4` = FALSE jest tu wnioskiem pośrednim (skrypt zwrócił `NotSupported`), nie osobnym odczytem. Przypadek `DetectOnly` nie ma `Snapshot`, więc brak zmian w rejestrze nie był tu osobno sprawdzany.
- `disk-hibernation` (`Flow=Full`): **Skipped** na Home i Pro. Powód z `cases.psd1`: „VM Hyper-V bez obsługi S4 – apply/undo do weryfikacji na sprzęcie”. Pominięte to wszystkie testy tego przypadku (10 z 10 pominiętych w `main`), nigdy zaliczone.
- **Nie sprawdzono (do weryfikacji na sprzęcie z obsługą hibernacji):** apply `powercfg /h off` i zniknięcie `hiberfil.sys`, undo `/h on`, zachowanie `SystemS4` po wyłączeniu, skutek dla Szybkiego uruchamiania, przywrócenie typu i rozmiaru pliku. Pozycja zostaje `risk=experimental`.

## disk.ntfs-8dot3

### Co zmienia
- Wybór `registry[]` zamiast `fsutil 8dot3name set 1`: narzędzie według własnego wyjścia zmienia tylko stan rejestru („The registry state is now: 1 (Disable 8dot3 name creation on all volumes)”), a dokumentacja MS opisuje tę wartość jako to, co ustawia parametr. VM nie sprawdzała, czy `fsutil` robi coś jeszcze (np. po stronie działającego systemu).

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro):

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): kopie zapasowe odwołujące się do nazw 8.3 też mogą przestać działać; zmiana dotyczy tylko nowych nazw, a na świeżym 26H2 dla C: nic nie zmienia.
- `requiresReboot` = false: MS nie podaje wymogu restartu dla `disable8dot3` (wniosek z braku zdania w dokumentacji, niepotwierdzony na VM). Nie testowano na VM, czy zapis rejestru działa na nowe pliki bez restartu (nie tworzono plików, `dir /x`).
- Zysku wydajności nie mierzono (wcześniej w programie: „zysku wydajności nie zmierzono”; od 2026-10-26 opis mówi tylko, co się zmienia).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `disk-ntfs-8dot3`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba **Passed**. Raporty lokalne, poza repozytorium; w przebiegu `main` testy na VM zaliczyły 140, 0 błędów, 10 pominiętych (Home i Pro identycznie).
Przypadek `disk-ntfs-8dot3` (`Flow=Full`, przebieg `main`), Home i Pro:
- Sprawdzono: `detect-before` = `NotApplied` (Setup ustawił 0, inaczej niż `original` 2), `apply` kod 0, `detect-after-apply` = `Applied` (rejestr = 1), `undo` kod 0, `detect-after-undo` = `NotApplied`. `SnapshotBefore` `NtfsDisable8dot3NameCreation` DWORD 0, `SnapshotDiff` pusty, więc undo przywróciło wartość ze snapshotu, nie fallback 2.
- Check: brak. Restartu nie było (`requiresReboot` = false).
- **Nie sprawdzono:** skutek na plikach (`dir /x`, nowe nazwy 8.3), stan woluminu C: (`fsutil 8dot3name query`), czy zapis działa na nowe pliki bez restartu; sprawdzana jest tylko globalna wartość rejestru.

## disk.ntfs-last-access

### Źródła
- https://winaero.com/disable-ntfs-last-access-time-updates-in-windows-10 – hint, dostęp 2026-10-17: tryby 0-3 i `0x8000000N` (poza dokumentacją MS).

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro):

### Detekcja i undo
- Detekcja (skrypt, maska dolnych 2 bitów wartości DWord): `(v & 3)` równe 1 lub 3 -> `Applied`; `(v & 3)` równe 0 lub 2, brak wartości albo typ inny niż DWord -> `NotApplied`. Flaga `0x80000000` jest stała w każdym zaobserwowanym stanie, o trybie decyduje reszta. Stany: `0x80000002` (zarządzane przez system, aktualizacje włączone; domyślny), `0x80000000` (zarządzane przez użytkownika, włączone), `0x80000001` (zarządzane przez użytkownika, wyłączone), `0x80000003` (zarządzane przez system, wyłączone wg hintu Winaero). Gołe `1` i `3` bez flagi też są `Applied` (MS dokumentuje 0 i 1). Tryb 3 nie był obserwowany na 26H2; jego rozpoznanie opiera się na hincie i masce, nie na odczycie VM.
- Dlaczego skrypt: silnik porównuje w `registry[]` całe wartości, a maski nie obsługuje, więc przy porównaniu z dokładnym `0x80000001` użytkownik, który ma już wyłączone aktualizacje w trybie 3 (albo gołe `1`), widziałby pozycję jako „do zastosowania”. API C# samo nie wystarcza; przejście na skrypt (zgodnie z zasadą „skrypty tylko gdy API nie wystarcza”) jest jedyną drogą do maski. Rejestr zgadza się z `query` dla zaobserwowanych 0/1/2.

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): MS: parametr może wpływać na Backup i Remote Storage; rozbieżność restartu między MS a `fsutil` (zdecydowano wg MS: wymagany restart).
- Wg hintu Winaero w trybie system managed znacznik czasu jest modyfikowany przy starcie systemu, a pojedyncze komentarze mówią, że `0x80000003` wracało do `0x80000002` po restarcie; niepotwierdzone, tryb 3 poza zakresem.
- Nie testowano na VM: skutek na `LastAccessTime` plików.
- Zysku wydajności nie mierzono (opis w programie od 2026-10-26 do wersji 4.0.9 mówił tylko o mniejszej liczbie drobnych zapisów; obecny mówi wprost: „Zysk niepotwierdzony – szybkości dysku nie sprawdzono.”).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadki `disk-ntfs-last-access-mode3`, `disk-ntfs-last-access`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (13:51, build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (212 zaliczonych / 0 błędów / 10 pominiętych na każdej VM; pominięte to wyłącznie `disk-hibernation`). Raporty lokalne, poza repozytorium. Przebieg odświeżony po zmianie detekcji (maska bitów zamiast porównania dokładnej wartości `0x80000001`); wcześniejszy przebieg (2026-10-18 08:04, 13/13 w przebiegu Reboot) dotyczył poprzedniej detekcji.
Przypadek `disk-ntfs-last-access` (`Flow=Reboot`, przebieg `reboot-disk-ntfs-last-access`, osobny przebieg od czystego checkpointu; testy na VM 14/14 na Home i Pro), Home i Pro identycznie:
- Sprawdzono: `detect-before` = `NotApplied`, `apply` = `Applied` (`requiresReboot` = true), `detect-after-apply` = `Applied`, **prawdziwy restart** (potwierdzony), `detect-after-reboot` = `Applied`, `undo` = `Undone`, `detect-after-undo` = `NotApplied`. Restart nie cofnął ustawienia na VM.
- Przypadek `disk-ntfs-last-access-mode3` (`DetectOnly`, w przebiegu `main`): Setup zapisał `0x80000003` przez API .NET, detekcja = `Applied` (zgodnie z maską bitów).
- Check: brak.
- **Nie sprawdzono:** skutku na `LastAccessTime` plików i zachowania na sprzęcie. Szczegółowe wartości snapshotu z odświeżonego przebiegu nie były tu analizowane (ostatnia analiza `SnapshotDiff` pochodzi z wcześniejszego przebiegu: undo przywróciło wartość ze snapshotu, nie fallback).

## disk.reserved-storage

### Co zmienia
- Rejestr `ReserveManager` nie jest zapisywany ani czytany (`ShippedWithReserves` jest stałe i nie odzwierciedla stanu; hint, nie MS).

### Źródła
- Odczyt jednej maszyny spoza testów (Windows 11 Pro 26200, nie VM), 2026-10-18, tylko do odczytu: skrypty `detect` i `capture` zwróciły `Applied` / `Disabled`.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18:

### Detekcja i undo
- Błąd „reserved storage is in use” / oczekująca aktualizacja: cmdlet rzuca błąd, skrypt kończy się kodem 1 z komunikatem MS, detekcja dalej mówi prawdę (`NotApplied`), apply kończy się niepowodzeniem, a silnik uruchamia rollback (`Restore` skryptu undo). Undo jest idempotentne: gdy `Get-` zwraca już stan ze snapshotu (tu: `Enabled`, bo nic się nie zmieniło), kończy się kodem 0 bez wywołania `Set-` (które też by padło na „in use”). Dzięki temu rollback się udaje i wynik silnika to `FailedRolledBack` (wpis w historii zmian `Aborted`), a nie `FailedRollbackIncomplete` z aktywnym wpisem (mechanizm w `TweakEngine.Apply.cs`: `RollBack`; wynik silnika nie ma osobnego testu, jest wnioskiem z kodu, test jednostkowy sprawdza skrypt undo). Pokryte testem jednostkowym bez prawdziwego polecenia; **zachowanie przy prawdziwej oczekującej aktualizacji nie było odtwarzane** na VM.
- **Co zostaje po undo:** wartość `MiscPolicyInfo` w `ReserveManager`, której przed zmianą nie było. Dlatego w `Snapshot` przypadku VM jest tylko `ReserveManager\PassedPolicy`, a `MiscPolicyInfo` celowo zostaje poza nim (dałoby to fałszywą czerwień); stan weryfikuje dodatkowo Check czytający `PassedPolicy` z rejestru. Miejsce zwolnione po wyłączeniu może być widoczne dopiero po zakończeniu serwisowania, a po ponownym włączeniu rezerwa może pojawić się dopiero po kolejnej aktualizacji (hint).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): operacja niemożliwa w trakcie serwisowania; `MiscPolicyInfo` zostaje po cofnięciu.
- Nie testowano na VM: zachowanie przy oczekującej aktualizacji, rzeczywisty rozmiar rezerwy (w rejestrze `BaseHardReserveSize` = 5 GiB, `BaseSoftReserveSize` = 1,5 GiB to wartości bazowe, nie zmierzony rozmiar).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `disk-reserved-storage`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba **Passed**. Raporty lokalne, poza repozytorium; w przebiegu `main` testy na VM zaliczyły 140, 0 błędów, 10 pominiętych (Home i Pro identycznie).
Przypadek `disk-reserved-storage` (`Flow=Full`, przebieg `main`), Home i Pro:
- Sprawdzono: `detect-before` = `NotApplied` (cmdlet: `Enabled`), `apply` kod 0, `detect-after-apply` = `Applied`, `undo` kod 0, `detect-after-undo` = `NotApplied`. Niezależny od cmdletu **Check**: `CheckAfterApplyResult` = `Passed` (`ReserveManager\PassedPolicy` = 0), `CheckAfterUndoResult` = `Passed` (`PassedPolicy` = 1). `SnapshotDiff` pusty dla `PassedPolicy` (przed 1, po undo 1). `MiscPolicyInfo` nie jest w Snapshot ani w Check (zostaje po undo, zgodnie z opisem powyżej).
- **Nie sprawdzono:** zachowanie przy oczekującej aktualizacji (tylko test jednostkowy, bez prawdziwego polecenia), rzeczywisty rozmiar rezerwy, środowiska zarządzane (WSUS/ConfigMgr).
