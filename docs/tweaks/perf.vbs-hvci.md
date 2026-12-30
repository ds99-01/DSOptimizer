# perf.vbs-hvci – Wyłącz integralność pamięci (HVCI)

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: eksperymentalne, w ograniczonym zakresie. Tylko wąski wariant (memory integrity, `Scenarios\HypervisorEnforcedCodeIntegrity\Enabled` = 0), którego wartość „wyłączone” podaje Microsoft. Wariant z poprzedniej wersji (dodatkowo `EnableVirtualizationBasedSecurity` = 0) nie wchodzi: MS nie potwierdza tej wartości jako „wyłączone”, a wyłączałby też podstawę Credential Guard. Wyłączenie memory integrity obniża ochronę jądra, więc to świadoma decyzja użytkownika, nie „optymalizacja”.

## Co zmienia
- Rejestr (`registry[]`, zapis przez API C#): `HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity`, wartość `Enabled`, **DWord**, `0`. `scope=machine`, `requiresReboot=true`. Na świeżym 26H2 klucz i wartość nie istnieją, więc `original` = `<RemoveEntry>`.
- Skrypt (`script`) niczego nie zapisuje w rejestrze. Robi dwie rzeczy: `detect` odczytuje `Win32_DeviceGuard` (czy memory integrity działa), a `capture` odmawia zmiany (przed jakimkolwiek zapisem), gdy `Scenarios\HypervisorEnforcedCodeIntegrity\Locked` oznacza blokadę UEFI. Wartość i klucz zapisuje i cofa silnik programu.
- Nie dotyka: `EnableVirtualizationBasedSecurity`, `WasEnabledBy`, `LsaCfgFlags`, `Locked`, `HVCIEnabled` ani BCD.

### Decyzja: `registry[]` + `script`, a nie sam `script`
Stan pozycji składa się z wpisu rejestru i odczytu skryptu (`StateAggregator`): `Applied` tylko gdy oba się zgadzają, `NotApplied` gdy żaden, w pozostałych przypadkach `Partial`. Gdy konfiguracja to już `Enabled` = 0, a memory integrity jeszcze działa, wynikiem jest `Partial`, a program zgłasza po zapisie `PendingReboot`. Po restarcie, gdy ochrona przestaje działać, stan zmienia się w `Applied`.

Rejestr nie jest zapisywany skryptem, bo tylko dla `registry[]` silnik sam usuwa przy cofaniu pusty klucz utworzony przez apply.

Skrypt jest potrzebny do odmowy przy blokadzie UEFI. Jego `capture` biegnie przed jakąkolwiek zmianą, a błąd przerywa apply przed zapisem rejestru i historii zmian. Sam `apply` skryptu niczego nie robi: biegnie już po zapisie rejestru, więc odmowa w tym miejscu byłaby wycofaniem zmiany, a nie odmową przed nią.

## Źródła
- https://learn.microsoft.com/en-us/windows/security/hardware-security/enable-virtualization-based-protection-of-code-integrity – MS Learn, dostęp 2026-10-18 (ms.date 2026-08-14): nazwy memory integrity = HVCI; klucze `Scenarios\HypervisorEnforcedCodeIntegrity` (`Enabled`, `Locked`, `WasEnabledBy`); **`reg add ... /v Enabled /t REG_DWORD /d 0 /f`** jako wyłączenie (sekcja Troubleshooting); blokada UEFI (wyłączenie wymaga dostępu do UEFI i wyłączenia Secure Boot); `Win32_DeviceGuard`: `SecurityServicesRunning`, kod 2 = memory integrity; zmiana wymaga restartu. Dostęp 2026-12-30 (ms.date 2026-10-21), przed czym chroni: „This feature helps prevent attacks that attempt to modify kernel-mode code for things like drivers.” oraz „HVCI also enforces the Microsoft vulnerable-driver blocklist”.
- https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/oem-hvci-enablement – MS Learn, dostęp 2026-10-18 (updated_at 2026-06-12): memory integrity domyślnie włączone na czystych instalacjach Windows 11 na zgodnym sprzęcie; Windows 11 22H2 i nowsze pokazuje w Windows Security ostrzeżenie, gdy jest wyłączone.
- https://learn.microsoft.com/en-us/windows/security/identity-protection/credential-guard/configure – MS Learn, dostęp 2026-10-18 (updated_at 2026-10-08): osobny przełącznik Credential Guard (`LsaCfgFlags`); powód, dla którego nie zerujemy `EnableVirtualizationBasedSecurity`.
- https://techcommunity.microsoft.com/blog/windows-itpro-blog/expanding-memory-integrity-protection-across-windows-devices/4551984 – wpis MS (Windows IT Pro Blog), dostęp 2026-10-18: potwierdzone są tylko tytuł i adres (zapowiedź rozszerzenia ochrony na kolejne urządzenia); treść strony nie została pobrana. Data „od października 2026” pochodzi z doniesień prasowych, nie od Microsoftu; kryteriów katalog nie podaje.
- Odczyt VM 26H2 Home i Pro, 2026-10-18.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (build 26300.9457), 2026-10-18 (Home = Pro), Gen2:
- `Win32_DeviceGuard`: `VirtualizationBasedSecurityStatus` = 0 (wg MS: VBS niewłączone), `SecurityServicesConfigured` = [0], `SecurityServicesRunning` = [0]. Memory integrity **nie działa** na świeżej VM.
- Klucz `...\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity` **nie istnieje** (brak `Enabled`, `Locked`, `WasEnabledBy`). Klucz `Control\CI\State` nie istnieje (brak `HVCIEnabled`). W `Control\DeviceGuard` brak wartości VBS; `LsaCfgFlags` brak.
- Wniosek: `original` dla `Enabled` = brak wartości i brak klucza (`<RemoveEntry>`). `CI\State\HVCIEnabled` nie nadaje się na sygnał detekcji (na świeżym systemie brak klucza), więc nie jest używany.

## Detekcja i undo
Stan składa się z dwóch sygnałów (patrz „Decyzja” wyżej), oba liczbowe, bez parsowania tekstu zależnego od języka:
1. Konfiguracja (`registry[]`): `Enabled` = DWORD 0 → `Match`; brak wartości, 1 albo inny typ → `Mismatch`.
2. Realny stan (`script.detect`), w tej kolejności:
   - Najpierw odczyt `Enabled` (tylko odczyt). Brak wartości, typ inny niż DWord albo wartość ≠ 0 → skrypt zwraca `NotApplied` i **nie pyta CIM**: bez konfiguracji `Enabled` = 0 to narzędzie niczego nie zastosowało, więc stan usługi nie ma znaczenia.
   - Tylko przy `Enabled` = DWord 0: `Get-CimInstance Win32_DeviceGuard` (przestrzeń `root\Microsoft\Windows\DeviceGuard`), pole `SecurityServicesRunning` jest tablicą, więc sprawdzane jest zawieranie wartości 2 (a nie równość). Zawiera 2 → `NotApplied`, w przeciwnym razie `Applied`. Błąd CIM, a także brak odpowiedzi (`$null` zamiast instancji, instancja bez `SecurityServicesRunning` albo pusta tablica), kończy skrypt kodem ≠ 0 (stan nieznany), nigdy `Applied`.

Wynik tweaka: `Applied` tylko gdy konfiguracja = 0 **i** memory integrity nie działa. Konfiguracja 0, a usługa jeszcze działa (przed restartem) → `Partial`; po zapisie z `requiresReboot=true` daje to wynik `PendingReboot`, po restarcie `Applied`. Brak konfiguracji (świeża VM, stan po cofnięciu, memory integrity włączone przez Windows) → `NotApplied`, niezależnie od `SecurityServicesRunning`. Po cofnięciu stan to `NotApplied` także przed restartem.

Apply na systemie, gdzie memory integrity nie działa (VM): zapis `Enabled` = 0 daje od razu `Applied` z flagą `requiresReboot`. Odmowa przy blokadzie: `capture` czyta `Scenarios\HypervisorEnforcedCodeIntegrity\Locked` (tylko odczyt): brak wartości albo DWORD 0 → `Unlocked`; DWORD 1 → błąd z komunikatem o blokadzie UEFI i wyłączeniu Secure Boot; każdy inny typ lub wartość → błąd (nie zgadujemy). Błąd `capture` przerywa apply przed jakąkolwiek zmianą (rejestru i journala), wynik `Failed`, nie sukces. Czy rejestrowe `Locked` = 1 zawsze odpowiada blokadzie w firmware, MS nie opisuje, dlatego odmowa jest ostrożna.

Undo: silnik przywraca `Enabled` ze snapshotu z journala (poprzednia wartość albo jej brak); gdy wartości nie było, usuwa ją, a tą regułą także pusty klucz utworzony przez apply. Fallback `original` = `<RemoveEntry>`. Przywrócenie `Enabled` = 1 (jeśli było) działa po restarcie. Skrypt `undo` niczego nie zmienia, o ile w journalu jest wpis.

**Cofnięcie działa tylko po apply wykonanym tym narzędziem.** Bez wpisu w historii zmian (ścieżka „wartości domyślne z katalogu”) nie wiadomo, czy memory integrity było włączone, a `original` = `<RemoveEntry>` z VM jest prawdą tylko dla sprzętu bez HVCI (tam, gdzie HVCI jest domyślnie włączone, „domyślne” to `Enabled` = 1). Dlatego skrypt `undo` przy pustym `$Snapshot` kończy się błędem (komunikat: brak wpisu w historii zmian, nic nie zmieniono, ustaw ręcznie w Windows Security). Cofanie idzie od końca (najpierw skrypt, potem rejestr) i przerywa na pierwszym błędzie, więc `Enabled` zostaje nietknięte, a wynik to `UndoIncomplete` (kod CLI 4), nie sukces.

Blokada i polityki: gdy VBS jest zablokowane (`Control\DeviceGuard\Locked`) albo memory integrity wymuszają GPO/MDM, zapis `Enabled` = 0 może nie zadziałać, a pozycja zostanie w `Partial` / `PendingReboot`. Fałszywego `Applied` nie ma (detekcja czyta też `Win32_DeviceGuard`). Nie zweryfikowano (brak takiego sprzętu ani konfiguracji w testach).

## Ryzyka i ostrzeżenia
- `risk=experimental`.
- Ostrzeżenia w katalogu: „Słabsza ochrona jądra systemu przed złośliwymi sterownikami. Zabezpieczenia Windows pokażą ostrzeżenie.” oraz „Cofniesz tylko zmianę zrobioną w DSOptimizerze. W innym wypadku włącz ochronę ręcznie w Zabezpieczeniach Windows.”
- Wyłączenie obniża ochronę jądra. MS włącza memory integrity domyślnie na czystych instalacjach na zgodnym sprzęcie i zapowiada rozszerzenie na kolejne urządzenia (wpis Windows IT Pro Blog; data „od października 2026” pochodzi z doniesień prasowych, nie od Microsoftu).
- Windows Security pokaże ostrzeżenie.
- Przy blokadzie UEFI pozycja odmawia, a wyłączenie wymaga wyłączenia Secure Boot.
- Bez twierdzeń o WSL2/Hyper-V/Docker (żadne pobrane źródło MS tego nie mówi) i bez liczb wydajności (opis „10-25% CPU” z poprzedniej wersji nie ma źródła MS).
- Wpływu na wydajność nie mierzono, a Microsoft nie podaje zysku.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): zapis, restart i cofnięcie konfiguracji **Passed** na każdej wersji.
- Szczegóły z 2026-10-18, tak samo na Home i Pro: po zastosowaniu `Applied`, po prawdziwym restarcie nadal `Applied`, a klucz `HypervisorEnforcedCodeIntegrity` utworzony przez apply po cofnięciu nie istnieje. Przed zmianą i po cofnięciu program pokazywał wtedy `Partial`, bo działała wcześniejsza wersja detekcji.
- Po poprawce detekcji, 2026-10-21: przed zmianą `NotApplied`, po zastosowaniu i po restarcie `Applied`, po cofnięciu `NotApplied`.

**Realny stan nietestowany na VM:** na świeżej VM Gen2 memory integrity nie działa (`VirtualizationBasedSecurityStatus` = 0). Test sprawdza więc konfigurację (zapis, restart, undo, zniknięcie klucza) oraz to, że `Win32_DeviceGuard` dalej nie raportuje 2 w `SecurityServicesRunning`, a nie samo wyłączenie działającej ochrony. Scenariusz „konfiguracja wyłączona, memory integrity jeszcze działa” (`PendingReboot`, potem `Applied` po restarcie), odmowę przy `Locked` = 1 i detekcję z różnych tablic `SecurityServicesRunning` pokrywają testy jednostkowe, bez prawdziwego polecenia.

**Nie sprawdzono:** czy VBS wystartuje po włączeniu na VM Gen2, zachowania przy prawdziwej blokadzie UEFI, skutku na sprzęcie z działającym memory integrity.
