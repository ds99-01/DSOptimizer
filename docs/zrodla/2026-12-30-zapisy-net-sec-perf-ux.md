# Zapisy z testów: pozycje `net.*`, `sec.*`, `perf.*` i `ux.*`

Pełne zapisy z testów na VM od 2026-10-18 do 2026-12-28 (Windows 11 26H2, buildy 26300.9457 i 26300.10251). Fragmenty są wycięte dosłownie
z opisów pozycji w `docs/tweaks` 2026-12-30, gdy opisy skrócono. Każda sekcja to jedna pozycja, a śródtytuły to sekcje opisu, z których
pochodzi tekst. Aktualny opis pozycji jest w jej pliku w `docs/tweaks`; tutaj są zdania w brzmieniu sprzed skrócenia.

## net.ipv6-disable

### Werdykt 26H2
Portować jako `experimental`, z ostrzeżeniami dosłownie z MS: wartość 0xFF jest udokumentowana („IPv6 disabled”), ale MS wprost nie zaleca wyłączania IPv6 i poleca Prefer IPv4 (`net.ipv6-prefer-ipv4`). Opis z poprzedniej wersji („odciąża DNS”, „przyspiesza rozwiązywanie nazw”) i ostrzeżenia o Intune/DirectAccess nie mają źródła MS, więc nie wchodzą do katalogu. Alias z poprzedniej wersji: `net_ipv6`.

### Źródła
- https://learn.microsoft.com/en-us/troubleshoot/windows-server/networking/configure-ipv6-in-windows – MS, dostęp 2026-10-18 (pobrana dwukrotnie): 255 / 0xFF / `1111 1111` = IPv6 disabled (max); „We don't recommend that you disable IPv6 or IPv6 components or unbind IPv6 from interfaces. If you do, some Windows components might not function”; „You cannot completely disable IPv6… you will still be able to run ping `::1`”; pole wyboru IPv6 karty nie zmienia stanu (oczekiwane zachowanie); 0xffffffff -> opóźnienie startu o pięć sekund; „Values other than 0 or 32 causes the Routing and Remote Access service to fail”; wymagany restart.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro):

### Detekcja i undo
- Konflikt z `net.ipv6-prefer-ipv4` (ta sama wartość rejestru): silnik wymusza pole `conflicts`. Apply tej pozycji jest odrzucany (`Refused`, bez żadnego zapisu i bez zmiany journala), dopóki `net.ipv6-prefer-ipv4` ma aktywny wpis w historii zmian; trzeba ją najpierw cofnąć, po czym Apply się powiedzie (testy silnika na atrapach). Gdy journala nie da się odczytać, Apply kończy się `Failed` bez zapisu (nie przepuszcza konfliktu). Cofnięcie tej pozycji bez własnego wpisu w historii zmian (undo z wartości domyślnych) też jest odrzucane (`Refused`), dopóki `net.ipv6-prefer-ipv4` jest aktywna, żeby nie nadpisać jej wartości. Ograniczenie: konflikt dotyczy tylko wpisów w historii zmian, wartość `DisabledComponents` ustawiona ręcznie poza narzędziem nie jest wykrywana jako konflikt (apply ją nadpisze, a undo przywróci ze snapshotu).
- Bez `CheckAfterApply` z polityką prefiksów: MS nie definiuje, jak `Get-NetPrefixPolicy` wygląda przy 0xFF.

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): zalecane Prefer IPv4 zamiast wyłączania; usługa Routing and Remote Access przestaje działać przy wartościach innych niż 0 i 32; `::1` nadal odpowiada, a pole wyboru IPv6 karty się nie zmienia; ta sama wartość co `net.ipv6-prefer-ipv4`, więc Apply jest odrzucany, dopóki ta pozycja jest aktywna (wartość ustawiona poza narzędziem nie jest wykrywana jako konflikt).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `net-ipv6-disable`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (Home 19:58, Pro 20:10; build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (278 zaliczonych / 0 błędów / 17 pominiętych na każdej VM). Raporty lokalne, poza repozytorium: `tests/vm/out/<data>/<VM>/<RunLabel>/`.
Przypadek `net-ipv6-disable` (`Flow=Reboot`, przebieg `reboot-net-ipv6-disable`, osobny przebieg od czystego checkpointu; testy na VM 14/14 na Home i Pro), **Passed**, Home i Pro identycznie:
- Sprawdzono: `detect-before` = `NotApplied` (`DisabledComponents` nie istnieje), `apply` = `Applied` (`requiresReboot` = true; snapshot po apply: DWORD 255 = 0xFF), `detect-after-apply` = `Applied`, **prawdziwy restart** (późniejszy `LastBootUpTime`, `MarkerGone` = true), `detect-after-reboot` = `Applied`, `undo` = `Undone` (`requiresReboot` = true), po drugim restarcie `detect-after-undo` = `NotApplied`. Stan końcowy = stan przed: wartość nieobecna, klucz `Tcpip6\Parameters` zostaje (`KeyPresentAfterUndo`), `SnapshotDiff` pusty.
- Bez `CheckAfterApply`: MS nie definiuje odczytu stanu stosu przy 0xFF (pole wyboru karty się nie zmienia), więc sprawdzana jest tylko wartość rejestru i jej trwałość po restarcie.

## net.ipv6-prefer-ipv4

### Werdykt 26H2
Portować jako `caution`: wartość 0x20 jest wprost udokumentowana przez MS jako „Prefer IPv4 over IPv6” i polecana zamiast wyłączania IPv6. Skutek sieciowy (kolejność adresów w ruchu) nie jest mierzony, bo VM nie mają sieci. Nowa pozycja, poprzednia wersja miała tylko pełne wyłączenie (`net.ipv6-disable`).

### Źródła
- https://learn.microsoft.com/en-us/troubleshoot/windows-server/networking/configure-ipv6-in-windows – MS, dostęp 2026-10-18 (pobrana dwukrotnie): `DisabledComponents` REG_DWORD, min 0x00 (domyślna), max 0xFF; „Prefer IPv4 over IPv6” = 32 / 0x20 / `xx1x xxxx`, „Recommended instead of disabling IPv6”; wymagany restart; „Values other than 0 or 32 causes the Routing and Remote Access service to fail” (0x20 jest dozwoloną wartością).

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro):

### Detekcja i undo
- Informacyjny `CheckAfterApply` w przypadku VM: `Get-NetPrefixPolicy` (CIM, bez tekstu zależnego od języka) po restarcie sprawdza, że precedencja `::ffff:0:0/96` jest większa niż `::/0` (porównanie liczbowe). Kryterium pochodzi ze strony MS „Configure IPv6 for advanced users” (zdanie: „The '::ffff:0:0/96' prefix should have a higher precedence than the '::/0' prefix”), a nie z niezależnego pomiaru ruchu. Prefix policy jest czytelna bez sieci (odczyt VM powyżej); wynik na VM po restarcie: sekcja „Test VM”.
- Konflikt z `net.ipv6-disable` (ta sama wartość rejestru): silnik wymusza pole `conflicts`. Apply tej pozycji jest odrzucany (`Refused`, bez żadnego zapisu i bez zmiany journala), dopóki `net.ipv6-disable` ma aktywny wpis w historii zmian; trzeba ją najpierw cofnąć, po czym Apply się powiedzie (testy silnika na atrapach). Gdy journala nie da się odczytać, Apply kończy się `Failed` bez zapisu (nie przepuszcza konfliktu). Cofnięcie tej pozycji bez własnego wpisu w historii zmian (undo z wartości domyślnych) też jest odrzucane (`Refused`), dopóki `net.ipv6-disable` jest aktywna, żeby nie nadpisać jej wartości. Ograniczenie: konflikt dotyczy tylko wpisów w historii zmian, wartość `DisabledComponents` ustawiona ręcznie poza narzędziem nie jest wykrywana jako konflikt (apply ją nadpisze, a undo przywróci ze snapshotu).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): zapisywana jest cała wartość (inne bity niż 0x20 są nadpisywane, rozpoznawane jest tylko dokładnie 0x20); ta sama wartość co `net.ipv6-disable`, więc Apply jest odrzucany, dopóki ta pozycja jest aktywna (wartość ustawiona poza narzędziem nie jest wykrywana jako konflikt); wpływ na ruch i aplikacje niezmierzony (VM bez sieci).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `net-ipv6-prefer-ipv4`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (Home 19:58, Pro 20:10; build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (278 zaliczonych / 0 błędów / 17 pominiętych na każdej VM). Raporty lokalne, poza repozytorium: `tests/vm/out/<data>/<VM>/<RunLabel>/`.
Przypadek `net-ipv6-prefer-ipv4` (`Flow=Reboot`, przebieg `reboot-net-ipv6-prefer-ipv4`, osobny przebieg od czystego checkpointu; testy na VM 15/15 na Home i Pro), **Passed**, Home i Pro identycznie:
- Sprawdzono: `detect-before` = `NotApplied` (wartości `DisabledComponents` brak), `apply` = `Applied` (`requiresReboot` = true; snapshot po apply: DWORD 32 = 0x20), `detect-after-apply` = `Applied`, **prawdziwy restart** (późniejszy `LastBootUpTime`, `MarkerGone` = true), `detect-after-reboot` = `Applied`, `undo` = `Undone` (`requiresReboot` = true), po drugim restarcie `detect-after-undo` = `NotApplied`. Stan końcowy = stan przed: wartość nieobecna, klucz `Tcpip6\Parameters` zostaje (`KeyPresentAfterUndo`), `SnapshotDiff` pusty.
- `CheckAfterApply` (po restarcie, `Get-NetPrefixPolicy`): **Passed**. Skrypt wymaga dokładnie jednego wpisu `::ffff:0:0/96`, dokładnie jednego `::/0` i `Precedence` pierwszego większej niż drugiego. Przed zmianą odczyt z VM dawał 35 i 40 (czyli odwrotnie), więc kryterium rozróżnia stan przed i po. Konkretne wartości po apply nie są zapisane w raporcie (tylko wynik Passed). Kryterium pochodzi ze zdania MS z sekcji o wykrywaniu i cofaniu; VM potwierdziła je jako zachowanie `Get-NetPrefixPolicy` po restarcie, nie jako skutek w ruchu.
- W przebiegu 20261018-195830 `CheckAfterUndo` nie było zdefiniowane: powrót tablicy prefix policy do 35 / 40 po undo i restarcie nie został wtedy sprawdzony (sprawdzono tylko brak wartości w rejestrze i `NotApplied`). Po końcowym review dodano `CheckAfterUndo` (precedencja `::ffff:0:0/96` mniejsza niż `::/0`). W przebiegu 20261018-204534 (`reboot-net-ipv6-prefer-ipv4`, Home i Pro) `CheckAfterUndo` = **Passed**, tak samo jak `CheckAfterApply`: po undo i drugim restarcie precedencja `::ffff:0:0/96` jest znów mniejsza niż `::/0`.

## net.network-private

### Werdykt 26H2
Portować z ograniczeniem, jako `kind=action`, `risk=caution` (pozycja nowa; poprzednia wersja robiła to jako pierwszy krok `lan_godmode` dla **wszystkich** profili). Decyzje: zmieniane są wyłącznie **aktywne profile `Public`** (nigdy `DomainAuthenticated`, `Private` ani profile bez łączności), a brak takiego profilu to kod wyjścia ≠ 0 z komunikatem („Failed”), a nie zielone `Executed` bez efektu.

### Co zmienia
- Skrypt (`script.apply`, `-File`, PowerShell 5.1): przez funkcję pomocniczą `Get-DsoNetConnectionProfile` czyta `Get-NetConnectionProfile`, wybiera profile z `NetworkCategory` = `Public` oraz `IPv4Connectivity` lub `IPv6Connectivity` ≠ `Disconnected`, i dla każdego woła przez `Set-DsoNetConnectionProfileCategory` cmdlet `Set-NetConnectionProfile -InputObject <profil> -NetworkCategory Private`. Potem czyta profile ponownie i sprawdza kategorię każdego zmienionego (dopasowanie po `InterfaceIndex` i `Name`).
- Wyjście (stdout skryptu; silnik przy `Executed` przekazuje je w wyniku, a CLI w polu `message` raportu): dla każdego zmienionego profilu nazwa, alias interfejsu, indeks i poprzednia kategoria, plus gotowa wskazówka ręcznego cofnięcia (`-InterfaceIndex <n> -NetworkCategory Public`).
- Brak aktywnego profilu `Public` (także pusty wynik `Get-NetConnectionProfile`): `throw` z komunikatem „brak aktywnego połączenia w profilu publicznym – nic nie zmieniono”, kod wyjścia 1, nic nie zmienione.

### Źródła
- Hint (tylko ze streszczenia wyszukiwarki, nie z pełnej strony): wątki MS Q&A o błędzie „not found” przy filtrach `Set-NetConnectionProfile` oraz o „Provider load failure” przy odczycie `MSFT_NetConnectionProfile` przez .NET WMI; stąd odczyt cmdletem w PowerShell, nie klasą CIM z C#.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457, 2026-10-18; obie tak samo): `Get-NetConnectionProfile` zwraca **0 obiektów, bez błędu**; `Get-NetAdapter` pokazuje jedną kartę Ethernet (Microsoft Hyper-V Network Adapter) w stanie `Disconnected`; klasa CIM `MSFT_NetConnectionProfile` w `root\StandardCimv2` jest dostępna i pusta. Wartość `NetworkCategory` (nazwa enuma albo liczba) i `IPv4Connectivity` **nie były obserwowane** (brak obiektów do odczytu).

### Ryzyka i ostrzeżenia
- Polityka „Network List Manager Policies” (hint z MS Q&A) może blokować zmianę kategorii; zachowanie `Set-NetConnectionProfile` pod nią niesprawdzone. Odczyt zwrotny jej nie potwierdzi i akcja zakończy się `Failed`.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `net-network-private-no-network`; przypadek `net-network-private-change` pominięty (brak sieci na VM). Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (Home 19:58, Pro 20:10; build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (278 zaliczonych / 0 błędów / 17 pominiętych na każdej VM). Raporty lokalne, poza repozytorium: `tests/vm/out/<data>/<VM>/<RunLabel>/`.
Dwa przypadki w `tests/vm/cases.psd1` (`Flow=Execute`, `Catalog=BuiltIn`):
- `net-network-private-no-network`: **Passed** na Home i Pro. VM bez sieci (0 profili): `execute` kod 1, wynik `OperationFailed` / `Failed`, a `message` w raporcie przebiegu ma nienaruszone polskie znaki. Zapis dosłowny z raportu: „Skrypt zakończył się kodem 1: brak aktywnego połączenia w profilu publicznym – nic nie zmieniono” (kody Unicode: `ł` U+0142, `ń` U+0144, `ą` U+0105, `ę` U+0119, myślnik `–` U+2013, czyli komunikat przeszedł z PowerShell przez CLI do JSON bez uszkodzenia kodowania). Asercja `MessageContains = 'profilu publicznym'` (fragment bez polskich znaków) przeszła. `Check` (`@(Get-NetConnectionProfile).Count -eq 0`): **Passed**, stan = baseline VM, nic się nie pojawiło ani nie zmieniło. To jedyna ścieżka sprawdzalna na VM.
- `net-network-private-change`: **Skipped** („brak sieci na VM”), realna zmiana profilu `Public` → `Private`. Raportowane jako pominięte, nigdy jako zaliczone.
**Nietestowane na VM: brak sieci.** Nie sprawdzono: zmiany prawdziwego profilu, odczytu `NetworkCategory`/`IPv4Connectivity` jako nazw enumów na prawdziwym profilu (na VM są 0 profili, więc rzutowanie `[string]NetworkCategory` na prawdziwym profilu pozostaje niezmierzone; założenie: `[string]` daje angielską nazwę; gdyby było inaczej, skrypt zakończy się komunikatem „brak aktywnego połączenia…” zamiast zmieniać cokolwiek), zachowania zapory po zmianie ani zachowania pod polityką. Skutek sieciowy (widoczność komputera, reguły zapory) jest poza zakresem testów VM.

## net.smb-guest-access

### Werdykt 26H2
Portować z ograniczeniem, jako `risk=caution`: mechanizm jest udokumentowany przez Microsoft (`Set-SmbClientConfiguration -EnableInsecureGuestLogons`, polityka „Enable insecure guest logons”), ale MS wprost odradza włączanie gościa. Pozycja obniża zabezpieczenia cudzego komputera, więc ostrzeżenia są dosłownie z MS. Opis z poprzedniej wersji („komputery widoczne w sieci”) nie wchodzi: MS nie łączy dostępu gościa z widocznością komputerów w LAN. Alias z poprzedniej wersji: `lan_godmode`. Rozbicie względem poprzedniej wersji: ustawienia gościa i podpisywania są osobnymi pozycjami (`net.smb-signing-client-off`); usługi odnajdywania, NetBIOS, profil sieci i strona serwera SMB nie wchodzą (brak dowodu MS, że są potrzebne).

### Co zmienia
- Skrypt (`script.detect`): tylko odczyt, `Get-SmbClientConfiguration` przez funkcję pomocniczą `Get-DsoSmbClientSetting`, wartość logiczna `EnableInsecureGuestLogons`. Skrypt niczego nie zapisuje.
Stan tweaka składa się z wszystkich operacji biorących udział w detekcji (`StateAggregator.Aggregate`): `Applied` tylko gdy każda daje `Match`, `NotApplied` gdy żadna, w pozostałych przypadkach `Partial`. Wpis rejestru wyraża to, co narzędzie zapisało (i co journal potrafi cofnąć), a odczyt cmdletu to stan efektywny. Zamierzony projekt: rozjazd rejestru i cmdletu daje `Partial`, a apply, po którym stan nie jest `Applied`, nie jest zgłaszany jako sukces (rejestr wycofany). Zachowanie pod faktyczną polityką (np. Group Policy) nie zostało sprawdzone: nie sprawdzono, czy `Get-SmbClientConfiguration` uwzględnia politykę; jeśli nie, pozycja może pokazać zgodność mimo polityki; nie sprawdzono tego na VM z ustawioną polityką.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), build 26300.9457, 2026-10-18:

### Detekcja i undo
- Polityka przesłaniająca rejestr (rejestr 1, cmdlet `False`) → `Partial` w modelu testów jednostkowych (założenie projektu, że cmdlet pokazuje wartość efektywną). Ten scenariusz nie był zmierzony na VM; zachowanie pokrywają testy jednostkowe na modelu.
- **Obserwacja z VM (test na VM, 2026-10-18; Pro):** wartość polityki `HKLM\SOFTWARE\Policies\Microsoft\Windows\LanmanWorkstation\AllowInsecureGuestAuth` (DWORD) zmienia odczyt cmdletu: `EnableInsecureGuestLogons` False przed → **True** po zapisie polityki = 1 → False po jej usunięciu; na Home True przez cały czas (domyślnie True). Polityka wpływa więc na widok cmdletu niezależnie od `Parameters\AllowInsecureGuestAuth`. Konsekwencja dla agregacji wyżej (opis, bez nowych pomiarów): przy polityce 1 i braku wartości w `Parameters` rejestr daje `Mismatch`, a cmdlet True, więc stan to `Partial` (jak na świeżym Home), a nie `Applied`.
**Bez wpisu w historii zmian** (undo z wartości domyślnych) pozycja usuwa wartość `AllowInsecureGuestAuth`, czyli wraca wartość domyślna edycji (Home: `EnableInsecureGuestLogons` True, Pro: False; to odczyty stanu fabrycznego z VM, przy braku wartości w rejestrze). Nie obniża to ochrony poniżej stanu domyślnego Windows i nie zgaduje jednej wartości dla obu edycji. Usunięcie wartości przywraca domyślną edycji: potwierdził przebieg VM 2026-10-18 (`CheckAfterUndo`, zob. „Test VM”; dowód rozróżniający tylko na Pro, bo na Home zarówno brak wartości, jak i wartość 1 dają odczyt True). Wniosek „brak wartości = domyślna edycji” opiera się na odczycie stanu fabrycznego z VM (wartości nie było, cmdlet dawał Home True, Pro False) i na tym przebiegu. **Nie sprawdzono:** zachowania apply/undo pod polityką Group Policy ani po restarcie (zmierzony został tylko wpływ polityki na odczyt cmdletu, opisany wyżej).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `net-smb-guest-access`; przypadek `net-smb-lan-effect` pominięty (brak sieci i serwera SMB na VM). Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (Home 19:58, Pro 20:10; build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (278 zaliczonych / 0 błędów / 17 pominiętych na każdej VM). Raporty lokalne, poza repozytorium: `tests/vm/out/<data>/<VM>/<RunLabel>/`.
Przypadek `net-smb-guest-access` (`Flow=Full`, `Catalog=BuiltIn`, bez restartu), **Passed** na Home i Pro (Pester main 191/0/17):
- Sprawdzono (Pro): `detect-before` = `NotApplied`, `apply` = `Applied` (`requiresReboot` = false; snapshot po apply: DWORD 1), `detect-after-apply` = `Applied`, `undo` = `Undone`, `detect-after-undo` = `NotApplied`. **Home:** `detect-before` = `Partial` (rejestr bez wartości, cmdlet już True), po apply `Applied`, po undo `Partial` (zgodnie z sekcją o wykrywaniu i cofaniu). Stan końcowy = stan przed: wartość nieobecna, klucz `Parameters` zostaje (`KeyPresentAfterUndo`), `SnapshotDiff` pusty.
- `CheckAfterApply` (`(Get-SmbClientConfiguration).EnableInsecureGuestLogons -eq $true`, zaraz po apply, bez restartu): **Passed** na Home i Pro. Zapis przez API rejestru w C# jest więc widoczny w cmdlecie bez restartu. Rozstrzygający jest wynik na **Pro** (przed apply False, po apply True); na Home odczyt był True także przed apply, więc sam ten wynik na Home niczego nie dowodzi.
- `CheckAfterUndo` (odczyt cmdletu równy domyślnej edycji, edycja z `EditionID`: Home True, Pro False): **Passed** na obu. Po usunięciu wartości (undo ze snapshotu bez wartości) cmdlet wraca do domyślnej edycji. Rozstrzygający jest **Pro** (po apply True, po undo False); na Home brak rozróżnienia (True w obu stanach).
- `net-smb-lan-effect`: **Skipped** („brak sieci i serwera SMB na VM”), raportowane jako pominięte, nie zaliczone.
- **Nietestowane na VM: brak sieci i serwera SMB.** Nie sprawdzono: skutku w LAN (połączenie z gościem, widoczność komputerów), trwałości po restarcie oraz zachowania samej pozycji (apply/undo/detekcji) pod polityką Group Policy; zmierzony został tylko wpływ wartości polityki na odczyt cmdletu (zob. „Detekcja i undo”).

## net.smb-harden

### Werdykt 26H2
Portować z ograniczeniem, jako `kind=action`, `risk=caution` (decyzja z 2026-10-18: tylko klient SMB, `caution`, nie `safe`). Akcja ustawia dwa ustawienia klienta SMB na wartości, które Microsoft podaje jako bezpieczne: niezabezpieczone logowanie gościa wyłączone, podpisywanie wymagane. Stara pozycja `lan_panic` z poprzedniej wersji robiła więcej (wszystkie profile sieci na Public, zatrzymanie usług odnajdywania, NetBIOS), czego Microsoft nie opisuje jako utwardzania, więc tego nie przenosimy; opis „zabetonowanie usług sieciowych” był nieprawdziwy względem tego, co robi ta wersja.
Akcja nie ma detekcji, journala ani undo (`TweakEngine.Execute` uruchamia tylko `script.apply`). Jedynym dowodem skutku jest **odczyt zwrotny** w samym skrypcie: gdy nie zgadza się z oczekiwanym, skrypt kończy się kodem ≠ 0 i silnik zwraca `Failed` z komunikatem, a nie zielone `Executed`.

### Co zmienia
- Skrypt (`script.apply`, `-File`, PowerShell 5.1): przez funkcję pomocniczą `Set-DsoSmbClientSetting` wywołuje `Set-SmbClientConfiguration -EnableInsecureGuestLogons $false -RequireSecuritySignature $true -Force`, a potem przez `Get-DsoSmbClientSetting` czyta z `Get-SmbClientConfiguration` wartości logiczne `EnableInsecureGuestLogons` i `RequireSecuritySignature`.
- Odczyt zwrotny: obie wartości muszą być typu bool i równe oczekiwanym (gość `False`, podpisywanie `True`). Brak wartości logicznej (błąd cmdletu, `$null`, tekst) albo rozjazd = wyjątek, kod wyjścia 1, komunikat na stderr („Odczyt zwrotny nie zgadza się z oczekiwanym: …”).

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), build 26300.9457, 2026-10-18:

### Detekcja i undo
Brak detekcji (`kind=action`): w UI nie ma wiersza stanu, a ponowne uruchomienie zawsze wykonuje zapis i odczyt zwrotny. Jedyny dowód skutku to kod wyjścia i komunikat. Stdout akcji trafia do pola `message` raportu CLI (`Executed`), np. „Klient SMB: EnableInsecureGuestLogons = False, RequireSecuritySignature = True (odczyt zwrotny zgodny).”.

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): brak cofnięcia z poleceniem ręcznego cofnięcia; Microsoft „Windows disables insecure guest logons by default” + „We recommend that you don't enable insecure guest logons.” i zmiana względem stanu domyślnego Home; podpisywanie (już True na obu edycjach, ale wymuszenie może zablokować połączenia z urządzeniami bez podpisywania: `STATUS_INVALID_SIGNATURE`, „security policies block unauthenticated guest access”); nadpisanie stanu tweaków SMB z journala; zakres tylko klient; zachowanie pod polityką (GPO) niesprawdzone: zamierzenie to `Failed`, gdy odczyt zwrotny się nie zgadza, ale nie sprawdzono, czy `Get-SmbClientConfiguration` uwzględnia politykę; jeśli nie, akcja może zgłosić `Executed` (odczyt zwrotny zgodny) mimo polityki, która nadal przesłania ustawienie. Ograniczenie; nie sprawdzono tego na VM z polityką ustawioną oficjalnym narzędziem.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `net-smb-harden`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (Home 19:58, Pro 20:10; build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (278 zaliczonych / 0 błędów / 17 pominiętych na każdej VM). Raporty lokalne, poza repozytorium: `tests/vm/out/<data>/<VM>/<RunLabel>/`.
Przypadek `net-smb-harden` (`Flow=Execute`, `Catalog=BuiltIn`), **Passed** na Home i Pro (Pester main 191/0/17):
- Sprawdzono: `execute` kod 0, wynik `Executed`; pole `message` raportu CLI zawiera stdout akcji: „Klient SMB: EnableInsecureGuestLogons = False, RequireSecuritySignature = True (odczyt zwrotny zgodny).” `Check` (niezależny od skryptu akcji): **Passed**: cmdlet daje gość `False` i podpisywanie `True`, a DWORD-y w rejestrze to 0 i 1.
- `Cleanup` bez błędu (`CleanupError` brak): skrypt sprzątania ustawia wartości edycji cmdletem, usuwa jawne DWORD-y i sam rzuca wyjątek, gdy odczyt nie zgadza się z domyślną edycji, więc brak błędu oznacza, że **po usunięciu DWORD-ów odczyt cmdletu zgadza się z domyślną edycji** (Home: gość True, Pro: False; podpisywanie True). Ograniczenie: `Cleanup` ustawia przed usunięciem wartości już równe domyślnym, więc sam ten odczyt nie odróżnia „wróciło do domyślnej po usunięciu” od „odczyt się nie zmienił”. Mocniejszy dowód (zmiana odczytu po usunięciu wartości) dają `net.smb-guest-access` (Pro) i `net.smb-signing-client-off` (Home i Pro).
- `Snapshot` (`AllowInsecureGuestAuth`, `RequireSecuritySignature`): brak wartości przed i po `Cleanup`, `SnapshotDiff` pusty, czyli po przypadku nie zostały ślady w rejestrze.
- **Nietestowane na VM: brak sieci i serwera SMB.** Nie sprawdzono: połączeń z serwerem wymagającym lub niewspierającym podpisywania, połączeń z gościem, zachowania pod polityką (brak sieci i serwera SMB na VM).

## net.smb-signing-client-off

### Werdykt 26H2
Portować z ograniczeniem, jako `risk=caution`. Nowa pozycja (decyzja z 2026-10-18, rozbicie `lan_godmode`): MS opisuje podpisywanie i dostęp gościa jako osobne ustawienia, a na Windows 11 24H2 Pro/Enterprise/Education dostęp gościa wymaga też wyłączenia wymagania podpisywania („Requiring SMB signing also disables guest access to shares”). MS jednocześnie odradza wyłączanie podpisywania. Dotyczy tylko klienta SMB (połączenia wychodzące); serwer SMB nie jest ruszany (poprzednia wersja też go nie ruszała).

### Co zmienia
- Skrypt (`script.detect`): tylko odczyt, `Get-SmbClientConfiguration` przez funkcję pomocniczą `Get-DsoSmbClientSetting`, wartość logiczna `RequireSecuritySignature`. Niczego nie zapisuje.
- Decyzja o `registry[]` + `script.detect` jak w `net.smb-guest-access` (agregacja w `StateAggregator`; rozjazd rejestru i cmdletu daje `Partial`). Zachowanie pod faktyczną polityką (np. Group Policy) nie zostało sprawdzone: nie sprawdzono, czy `Get-SmbClientConfiguration` uwzględnia politykę; jeśli nie, pozycja może pokazać zgodność mimo polityki; nie sprawdzono tego na VM z ustawioną polityką.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), build 26300.9457, 2026-10-18 (Home = Pro):
- `Get-SmbClientConfiguration`: `RequireSecuritySignature` = **True** na obu edycjach (dane **nie potwierdzają** zdania MS, że Home nie wymaga podpisywania; sprzeczność tekstów MS zostaje w dokumentach, pomiar to True). `EnableSecuritySignature` = True.

### Detekcja i undo
Undo: snapshot z journala (poprzednia wartość albo brak; brak wraca jako brak, klucz `Parameters` zostaje). `original` = `<RemoveEntry>`. **Bez wpisu w historii zmian** pozycja usuwa wartość `RequireSecuritySignature`, czyli wraca wartość domyślna (na świeżym 26H2 Home i Pro odczyt przy braku wartości to True, czyli podpisywanie wymagane); zakładamy, że to przywraca stan domyślny, więc ochrona nie spada poniżej fabrycznej. Potwierdzone na VM 2026-10-18 (Home i Pro, „Test VM”): zapis przez API rejestru w C# jest od razu widoczny w `Get-SmbClientConfiguration` bez restartu, a po usunięciu wartości odczyt wraca do domyślnej (True). **Nie sprawdzono:** zachowania pod polityką ani po restarcie.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `net-smb-signing-client-off`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (Home 19:58, Pro 20:10; build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (278 zaliczonych / 0 błędów / 17 pominiętych na każdej VM). Raporty lokalne, poza repozytorium: `tests/vm/out/<data>/<VM>/<RunLabel>/`.
Przypadek `net-smb-signing-client-off` (`Flow=Full`, `Catalog=BuiltIn`, bez restartu), **Passed** na Home i Pro (Pester main 191/0/17), obie edycje identycznie:
- Sprawdzono: `detect-before` = `NotApplied` (wartości brak, cmdlet True), `apply` = `Applied` (`requiresReboot` = false; snapshot po apply: DWORD 0), `detect-after-apply` = `Applied`, `undo` = `Undone`, `detect-after-undo` = `NotApplied`. Stan końcowy = stan przed: wartość nieobecna, klucz `Parameters` zostaje, `SnapshotDiff` pusty.
- `CheckAfterApply` (`RequireSecuritySignature -eq $false`, zaraz po apply, bez restartu): **Passed**: zapis przez API rejestru jest widoczny w cmdlecie bez restartu (zmiana z True na False). `CheckAfterUndo` (`-eq $true`): **Passed**: po usunięciu wartości odczyt wraca do domyślnego True.
- `net-smb-lan-effect`: **Skipped** („brak sieci i serwera SMB na VM”).

## net.throttling-index

### Werdykt 26H2
Nieportowane (decyzja z 2026-10-18): `NetworkThrottlingIndex` nie ma dokumentacji MS, a `SystemResponsiveness` = 0 z poprzedniej wersji według MS jest traktowane jak 20, więc nic nie zmienia. Alias `net_throttle` z poprzedniej wersji nie ma pozycji w katalogu.

### Źródła
- https://learn.microsoft.com/en-us/windows/win32/procthread/multimedia-class-scheduler-service – MS, dostęp 2026-10-18 (pobrana dwukrotnie): `SystemResponsiveness` (REG_DWORD, zaokrąglanie do wielokrotności 10, wartości poniżej 10 i powyżej 100 traktowane jak 20, 100 wyłącza MMCSS); `NetworkThrottlingIndex` nie jest wymieniony.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro, tylko odczyt), klucz `SystemProfile`:

### Test VM
Nie dotyczy (pozycja nie jest portowana, w katalogu nie ma przypadku VM). Wykonano tylko odczyt wartości domyślnych na VM Home i Pro 2026-10-18 (10 i 20, patrz „Wartości domyślne na świeżym 26H2”). Zapisu 0xFFFFFFFF, trwałości po restarcie ani skutku sieciowego nie sprawdzono.

## sec.bitlocker-decrypt-c

### Werdykt 26H2
Portować jako `kind=action`, `risk=caution` (pozycja nowa; poprzednia wersja nie miała odszyfrowania, `sec_bitlocker_kill` to blokada automatycznego szyfrowania, czyli osobna pozycja `sec.bitlocker-prevent-auto`). Decyzje:

### Co zmienia
- Skrypt (`script.apply`, `-File`, PowerShell 5.1) woła WMI wyłącznie przez dwie funkcje pomocnicze: `Get-DsoVolumeConversionStatus` (zwraca obiekt z `ReturnValue`, `ConversionStatus`, `EncryptionPercentage`, a przy braku woluminu `$null`) i `Invoke-DsoVolumeDecrypt` (zwraca `ReturnValue` jako `uint32`). Prawdziwe ciała: `Get-CimInstance -Namespace root\CIMV2\Security\MicrosoftVolumeEncryption -ClassName Win32_EncryptableVolume -Filter "DriveLetter='C:'"` oraz `Invoke-CimMethod -MethodName 'GetConversionStatus'` / `'Decrypt'`. Testy jednostkowe zastępują oba helpery, bez prawdziwego polecenia; harness ma na nie i na `Invoke-CimMethod` bezpieczniki.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457, 2026-10-18):
- **Test na VM 2026-10-18 (22:45 Home, 22:51 Pro):** Home `ConversionStatus` = 2 (EncryptionInProgress), `EncryptionPercentage` = 78, `ProtectionStatus` = 0 (Off), 0 protektorów; Pro `ConversionStatus` = 0 (FullyDecrypted), `EncryptionPercentage` = 0, `ProtectionStatus` = 0.
- **Pełny przebieg VM `vm-run-20261019-002807` (2026-10-19):** akcja zastała automatyczne szyfrowanie urządzenia w toku na obu edycjach: Home 6% zaszyfrowane, Pro 78% zaszyfrowane (konto lokalne). Obserwacja: po starcie checkpointu `czysta-26H2` na Home i Pro działa automatyczne szyfrowanie urządzenia, a postęp w chwili akcji zmienia się między uruchomieniami. MS: szyfrowanie startuje w OOBE, a ochrona jest uzbrajana dopiero po zalogowaniu kontem Microsoft/Entra.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `sec-bitlocker-decrypt-c`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Ścieżka zaszyfrowanego dysku: prawdziwy `Decrypt` przećwiczony na VM na OBU edycjach (Home i Pro), bo po starcie checkpointu działa tam automatyczne szyfrowanie urządzenia; własnego szyfrowania w VM nie robimy (przyjęta decyzja). Nie sprawdzamy więc na VM: `Decrypt` na w pełni zaszyfrowanym dysku (`ConversionStatus` = 1), kodu `0x80310029` ani wznowienia (3, 5); te ścieżki są pokryte tylko testami jednostkowymi, bez prawdziwego polecenia.
Wyniki przebiegów VM (build 26300.9457, 2026-10-19):
- Pełny przebieg `vm-run-20261019-002807`: **Home Passed** (`Executed`, „Odszyfrowywanie C: rozpoczęte: 6% zaszyfrowane…”, `Check` Passed). **Pro: akcja `Executed`** („Odszyfrowywanie C: rozpoczęte: 78% zaszyfrowane…”), ale `Check` **Failed**: stary `Check` wymagał na Pro statusu 0, a odczyt zwrotny dał 3. To był błąd przypadku (założenie stabilnego stanu BitLockera na checkpoincie), nie akcji; poprawiony w przypadku testowym.
- Powtórka samego przypadku po poprawce, `vm-run-decrypt-20261019-005135`: **Home 4 zaliczone / 0 błędów** („…78% zaszyfrowane…”), **Pro 4 / 0** („…76% zaszyfrowane…”), `Check` (`ReturnValue` 0, `ConversionStatus` ∈ {3, 0}) Passed. Obie VM po przebiegach `Off` na checkpoincie `czysta-26H2`.
- Sprawdzono więc prawdziwą ścieżkę `Decrypt` + odczyt zwrotny na OBU edycjach, dzięki automatycznemu szyfrowaniu urządzenia działającemu po starcie checkpointu. Ścieżka „już odszyfrowany” (status 0) nie została zmierzona na VM; jest pokryta tylko testami jednostkowymi, bez prawdziwego polecenia (podobnie 1, 4, 3/5 i `0x80310029`).
- Przypadek `sec-bitlocker-decrypt-c` (`Flow=Execute`, `Catalog=BuiltIn`) jest w `tests/vm/cases.psd1`; ma jeden `Check` dla obu edycji: `GetConversionStatus` zwraca `ReturnValue` 0, a `ConversionStatus` jest 3 lub 0 (postęp auto-szyfrowania w momencie akcji jest niedeterministyczny).

## sec.bitlocker-prevent-auto

### Werdykt 26H2
Portować jako `caution`: mechanizm i typ wartości są wprost udokumentowane przez MS (dokument dla OEM), ale **skutek na działającym systemie nie jest opisany**. Auto-szyfrowanie startuje w OOBE, więc pozycja nie odszyfrowuje dysku i nie wiadomo z dokumentacji, czy zatrzyma szyfrowanie już rozpoczęte. Opis pozycji obiecuje tylko zapis wartości, którą MS podaje jako blokadę. Alias z poprzedniej wersji: `sec_bitlocker_kill`. Odszyfrowanie dysku to osobna akcja `sec.bitlocker-decrypt-c`.
**RED FLAG – licencja:** MS pisze, że wyłączanie szyfrowania urządzenia poza scenariuszem OEM „is prohibited as it violates the Windows 11 licensing requirements” (pełny cytat niżej). Zdanie występuje w dokumencie „for OEMs”, więc dotyczy producentów; dla użytkownika końcowego Windows ma w Ustawieniach przełącznik „Szyfrowanie urządzenia”. To interpretacja, nie porada prawna.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457, 2026-10-18; obie tak samo):
- `PreventDeviceEncryption`: **`Exists=false`** na Home i Pro (wartość nie istnieje; to co innego niż wartość `0`). Stąd `original` = `<RemoveEntry>` jest potwierdzone odczytem, a systemowy klucz `Control\BitLocker` przetrwa cofnięcie (undo usuwa tylko naszą wartość), więc `Expect.KeyPresentAfterUndo` w przypadku VM jest poprawne.
- Stan zaobserwowany po starcie checkpointu (konto lokalne): automatyczne szyfrowanie urządzenia było **w toku** na Home i Pro, a postęp zmienia się między uruchomieniami. Test na VM 2026-10-18: Home `ConversionStatus` = 2 (EncryptionInProgress), 78%, `ProtectionStatus` = 0 (Off), 0 protektorów (22:45); Pro `ConversionStatus` = 0, 0% (22:51). Pełny przebieg VM `vm-run-20261019-002807` (2026-10-19): Home 6% zaszyfrowane, Pro 78% zaszyfrowane. Podajemy to jako obserwację; zgodnie z MS szyfrowanie startuje w OOBE, a ochrona jest uzbrajana dopiero po zalogowaniu kontem Microsoft/Entra. Nie wyciągamy stąd wniosków o działaniu tej wartości.

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): pełne cytaty MS w sekcji „Źródła” (licencja poza scenariuszem OEM; brak zalecenia przy funkcji Recall); pozycja nie odszyfrowuje dysku (do tego `sec.bitlocker-decrypt-c`); MS opisuje wartość jako blokadę auto-szyfrowania przy pierwszym uruchomieniu (OOBE), a skutek na działającym systemie nie jest opisany.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `sec-bitlocker-prevent-auto`; przypadek `sec-bitlocker-prevent-auto-effect` pominięty (wymaga nowego OOBE, bo skutek dotyczy startu szyfrowania w OOBE; punkt kontrolny VM jest po OOBE). Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Pełny przebieg VM `vm-run-20261019-002807` (2026-10-19, ok. 00:28–00:46, build 26300.9457), Home i Pro, kod 0 dla przypadków tej pozycji. Raporty lokalne poza gitem (`tests/vm/out/<data>/<VM>/<RunLabel>/`).
- `sec-bitlocker-prevent-auto` (`Flow=Full`, `Catalog=BuiltIn`, snapshot wartości, `KeyPresentAfterUndo` dla klucza `Control\BitLocker`): **Passed** na Home i Pro. Sprawdzono: detekcja przed `NotApplied`, apply `Applied` (DWORD `PreventDeviceEncryption` = 1 w snapshocie po apply), detekcja po apply `Applied`, undo `Undone`, detekcja po undo `NotApplied`; stan końcowy = stan przed (wartość usunięta, `SnapshotDiff` pusty), klucz `Control\BitLocker` zostaje.
- `sec-bitlocker-prevent-auto-effect` (`Flow=DetectOnly`): **Skipped** na Home i Pro. Powód: skutek „szyfrowanie nie startuje” wymaga nowego OOBE z kontem Microsoft, a VM ma konto lokalne i checkpoint po OOBE. Raportowane jako pominięte, nie zaliczone.
- Podsumowanie przebiegu (wszystkie przypadki): Home 309 zaliczonych / 0 błędów / 21 pominiętych (`main` 221/0/21 + 6 przebiegów Reboot zielonych), Pro 308 / 1 / 21 (jedyny błąd to stary `Check` przypadku `sec-bitlocker-decrypt-c`, poprawiony później; zob. `sec.bitlocker-decrypt-c`).

## sec.take-ownership-menu

### Werdykt 26H2
Portować jako `caution`: mechanizm (statyczne verby w `HKLM\SOFTWARE\Classes`, podmenu z `ExtendedSubCommandsKey`, `Extended`, `AppliesTo`) jest opisany przez MS, a **konkretną strukturę, która działa na 26H2, rozstrzygnęły VM i ręczny test z UAC** (niżej). Pozycja dodaje wyłącznie wpisy menu; sama niczego nie przejmuje. Aliasy z poprzedniej wersji: `sec_take_ownership` (dodaj) i `sec_take_ownership_remove` (usuń) trafiają w tę jedną pozycję (apply = dodaj, undo = usuń). Całość w `registry[]` (API C#), bez skryptu, bez `reg.exe`, bez klucza `runas` na najwyższym poziomie.

### Źródła
- Surowe wyniki VM i testu ręcznego UAC: poza repozytorium.
#### Wyniki VM (maszyny `DSO-26H2-Home` i `DSO-26H2-Pro`, build 26300.9457, pl-PL)
- **(3) kolizje (2026-10-18):** w `HKLM\SOFTWARE\Classes\{*,Directory,Drive,Folder,AllFileSystemObjects}\shell` nie ma `runas` ani `DSOptimizer.TakeOwnership` (Home i Pro). Na `*` są tylko `pintohomefile`, `removeproperties`, `UpdateEncryptionSettingsWork`; na `Directory`: `cmd`, `find`, `Powershell`, `UpdateEncryptionSettings`.
- **(4a) widoczność (drugi przebieg pomiaru, po poprawce skryptu, 2026-10-18, `Shell.Application` `Verbs()`):** `Extended` ukrywa pozycję w `Verbs()` (zachowuje się jak menu bez Shift), a `Verbs()` nie rozwija menu kaskadowych; wpis podrzędny z `ExtendedSubCommandsKey` nigdy nie pojawia się na liście. **Dlatego widoczności i działania podmenu nie da się sprawdzić przez `Verbs()` i rozstrzygnął ją ręczny test w Explorerze.** Korzeń `C:\`: rejestracja pod `*` i `Directory` **nie** daje pozycji na `C:\` (pojawia się tylko przy `Drive` lub `Folder`).
- **(4b) `AppliesTo` (drugi przebieg pomiaru, po poprawce skryptu, 2026-10-18, tylko `Directory`):** kontrola pozytywna (`System.ItemName:="folder testowy"`) działa. Warianty A i C (`NOT ...:="C:\Windows"`) wykluczają tylko sam `C:\Windows`. **Wariant B** (ten w tabeli wyżej) wykluczył `C:\Windows`, `System32`, `C:\Windows\Temp` i `C:\`, a zostawił folder testowy. Ograniczenia: ścieżka `C:\Windows` jest stała, porównanie tekstowe; wynik dotyczy folderów (`Directory`), pliki pod `C:\Windows` nie były filtrowane przez AQS.
- **(5) rekurencja (test na VM, 2026-10-18):** `takeown /f <folder> /a /r /d Y` na polskim 26H2: exit 0, bez monitu, objął folder, plik, „podfolder bez list” (`Deny ListDirectory`) i plik w nim (Home i Pro). `icacls /setowner ... /t /c /l` zostawił plik w folderze bez List Folder przy poprzednim właścicielu (exit 0, ale „Odmowa dostępu”), więc do rekurencji wybrano `takeown`.
- **(6) nazwy specjalne (drugi przebieg pomiaru, po poprawce skryptu, 2026-10-18):** spacje, polskie litery, `&`, `^`, `!`: exit 0, właściciel `S-1-5-32-544` i jawna pełna kontrola Administratorów na celu (plik albo folder i jego dziecko), bez zmian czegokolwiek innego. Nazwy z `%` (także mieszane): **exit 1, nic się nie zmienia** (`takeown`: „File or Directory not found”; mechanizm: `cmd.exe` rozwija `%...%` także w cudzysłowie – wniosek, nie odczyt).
  - Wariant **sam podklucz** `ExtendedSubCommandsKey\Shell\runas` (dosłownie krok 3 MS): Explorer pokazał pozycję **bez strzałki podmenu**; kliknięcie dało komunikat „Z tym plikiem nie jest skojarzona aplikacja…”; nic się nie zmieniło (właściciel nadal `dso`). **Nie do użycia.**
  - Wariant **wartość `ExtendedSubCommandsKey` + podklucz** z `Extended`, **bez `AppliesTo`** i z etykietami „DSO: …” (zakres testu: tylko ta kombinacja, rejestrowana pod `*` i `Directory`): strzałka podmenu widoczna, po wyborze wpisu monit UAC, po zgodzie właściciel `S-1-5-32-544` na pliku, folderze, pliku w folderze, „podfolderze bez list” i pliku w nim. Jawne `(A;;FA;;;BA)` mają plik, folder i plik w folderze; „podfolder bez list” ma ACL `PAI(A;OI;FA;;;BA)(A;CI;FA;;;BA)` (patrz punkt „Podmiana ACL” niżej), a plik w nim `(A;;FA;;;BA)(A;ID;FA;;;BA)`. **Ta struktura jest podstawą wpisu do katalogu.**
  - **Zakres potwierdzeń:** `AppliesTo` (wariant B) sprawdzono pomiarem z punktu (4b) w `Verbs()`, na strukturach Plain i Subkey, bez `Extended`. Dokładnie wysyłana kombinacja (wartość + podklucz + `Extended` + `AppliesTo` na `Directory` + polskie etykiety) została potwierdzona jednym kliknięciem end-to-end na prawdziwej pozycji katalogu (2026-10-19). **Potwierdzone klikiem (VM Pro, sesja `dso`, po `--apply sec.take-ownership-menu` = `Applied`, 2026-10-19):** (a) plik w `C:\r14` → podmenu i monit UAC: tak; (b) folder: tak; (c) `C:\Windows` i `C:\Windows\System32` (foldery): pozycji brak, zgodnie z wykluczeniem `AppliesTo`; (d) plik w `C:\Windows`: pozycja jest (znane ograniczenie: wykluczenie dotyczy tylko folderów). Zgodne z opisem w tym dokumencie.

### Detekcja i undo
- Undo **nie cofa** zmian właściciela ani uprawnień zrobionych z menu: usuwa tylko pozycję menu.

### Ryzyka i ostrzeżenia
- Szczegóły ryzyk (część w szczegółach technicznych programu, część tylko tutaj):
  - Zmiana właściciela plików systemowych może zepsuć aktualizacje i Windows Resource Protection; stanu TrustedInstaller nie da się łatwo przywrócić.
  - Cofnij usuwa tylko menu i **nie cofa** zmian właściciela ani uprawnień.
  - **Podmiana ACL:** na folderze, którego administrator nie może wylistować, `takeown /r /d Y` **zastępuje całą listę ACL** (VM: po komendzie SDDL „podfolderu bez list” to `O:BAG:S-1-5-21-…-513D:PAI(A;OI;FA;;;BA)(A;CI;FA;;;BA)`: tylko Administratorzy, dziedziczenie wyłączone; SYSTEM i Users utracili dostęp). Przejęcie takich folderów, np. `C:\Program Files\WindowsApps`, może zepsuć aplikacje.
  - **Znak `%`:** nazwy zawierające `%` kończą się błędem (exit 1) i nic nie zmieniają, bo `cmd.exe` rozwija `%...%`. Spacje, polskie litery i `& ^ !` działają.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadki `sec-take-ownership-menu-en`, `sec-take-ownership-menu`; przypadek `sec-take-ownership-menu-effect` pominięty (wymaga kliknięcia z klawiszem Shift w klasycznym menu Eksploratora i zgody w UAC). Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Pełny przebieg VM `vm-run-20261019-002807` (2026-10-19, ok. 00:28–00:46, build 26300.9457), Home i Pro. Raporty lokalne poza gitem (`tests/vm/out/...`).
- `sec-take-ownership-menu` (`Flow=Full`, `Catalog=BuiltIn`, `Snapshot` wszystkich wartości, `KeyAbsentAfterUndo` obu kluczy `DSOptimizer.TakeOwnership`, wartownik `KeyPresentAfterUndo` pod `*\shell`): **Passed** na Home i Pro. Sprawdza strukturę rejestru (apply, detekcja `Applied`, undo, stan końcowy = przed, obce `*\shell\runas` nietknięte), bo `Extended` ukrywa pozycję w `Verbs()`, a `Verbs()` nie rozwija podmenu.
- `sec-take-ownership-menu-effect`: **Skipped** na Home i Pro (powód z `cases.psd1`: wymaga kliknięcia w klasycznym menu Explorera (Shift) i zgody w UAC; PowerShell Direct działa jako Administrator z pełnym tokenem bez UAC, a `Verbs()` nie pokazuje pozycji z `Extended` ani podmenu); raportowane jako pominięte, nie zaliczone. Działanie z menu (UAC) potwierdził ręczny test (wyżej; wariant wartość + podklucz + `Extended`, 2026-10-18/19).
- Podsumowanie przebiegu: Home 309 zaliczonych / 0 błędów / 21 pominiętych, Pro 308 / 1 / 21 (jedyny błąd: stary `Check` `sec-bitlocker-decrypt-c`, poprawiony później). Pominięte przypadki innych pozycji: `disk-hibernation`, `net-smb-lan-effect`, `net-network-private-change`.
- **Potwierdzone klikiem (VM Pro, sesja `dso`, po `--apply sec.take-ownership-menu` = `Applied`, 2026-10-19):** (a) plik w `C:\r14` → podmenu i monit UAC: tak; (b) folder: tak; (c) `C:\Windows` i `C:\Windows\System32` (foldery): pozycji brak, zgodnie z wykluczeniem `AppliesTo`; (d) plik w `C:\Windows`: pozycja jest (znane ograniczenie: wykluczenie dotyczy tylko folderów). Zgodne z opisem w tym dokumencie. Nadal niepotwierdzone: `takeown /d Y` sprawdzone na polskim 26H2 (pl-PL), na innych językach nie sprawdzano; nie testowano nazw z `%` w menu ani rekurencji na dużych drzewach.
- `sec-take-ownership-menu-en` (2026-10-29, przebieg `tests/vm/out/20261029-083728`, build 26300.9457, Home i Pro; tylko ten przypadek i `sec-take-ownership-menu`): ten sam przebieg co `sec-take-ownership-menu` (`Flow=Full`, `Catalog=BuiltIn`, ten sam `Setup` i `Snapshot`), ale CLI z `--lang en`. **Passed** na Home i Pro (oba przypadki; po 28 zaliczonych, 0 błędów, 0 pominiętych na VM): apply zapisał `MUIVerb` = `Take ownership` (`*` i `Directory`) i `Take ownership (administrator)` (oba `...\runas`), REG_SZ – niezależny odczyt `CheckAfterApply` i `AfterApplySnapshot`; detekcja po apply `Applied`, undo usunął oba klucze `DSOptimizer.TakeOwnership`, wartownik `*\shell\runas` został, stan końcowy = przed.

## perf.paging-executive

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro):
- Nie rozstrzygnięto: jaki jest mierzalny skutek i zachowanie przy VBS/HVCI (na VM VBS nie jest włączone). To, że wartość zostaje po zapisie 1 i prawdziwym restarcie, potwierdził przebieg VM (sekcja „Test VM”).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): kod jądra i sterowników zostaje w pamięci fizycznej; źródła MS są tylko archiwalne (2003/2007) i mówią o zysku jedynie na maszynach z dużą ilością pamięci i zależnie od aplikacji; brak dowodu korzyści na 26H2.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `perf-paging-executive`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (13:51, build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (212 zaliczonych / 0 błędów / 10 pominiętych na każdej VM; pominięte to wyłącznie `disk-hibernation`). Raporty lokalne, poza repozytorium.
Przypadek `perf-paging-executive` (`Flow=Reboot`, przebieg `reboot-perf-paging-executive`, osobny przebieg od czystego checkpointu; testy na VM 14/14 na Home i Pro), Home i Pro identycznie:
- Sprawdzono: `detect-before` = `NotApplied`, `apply` = `Applied` (`requiresReboot` = true), `detect-after-apply` = `Applied`, **prawdziwy restart** (potwierdzony późniejszym `LastBootUpTime` i zniknięciem ulotnego znacznika), `detect-after-reboot` = `Applied`, `undo` = `Undone` (`requiresReboot` = true, `finalState` = `NotApplied`), `detect-after-undo` = `NotApplied`. Stan końcowy = stan przed (DWORD 0).
- Przypadku „wartości brak na starcie” nie ma, bo na Home i Pro wartość istnieje; ścieżkę `<RemoveEntry>` pokrywa test jednostkowy, bez prawdziwego polecenia.
- **Nie sprawdzono:** skutku `DisablePagingExecutive` (system nie daje wskaźnika, a pozycja nie ma dowodu korzyści na 26H2), zachowania pod obciążeniem pamięci ani na sprzęcie. Sprawdzana jest tylko wartość rejestru i jej trwałość po restarcie.

## perf.spectre-mitigations

### Werdykt 26H2
Nieportowane: strona kliencka MS (KB4073119) kończy się na Windows 11 23H2, wyłączenie mitygacji obniża ochronę na cudzym komputerze bez zmierzonej korzyści, a detekcja widzi tylko rejestr, nie rzeczywisty stan mitygacji. Decyzja z 2026-10-18. Alias `cpu_spectre` z poprzedniej wersji nie ma pozycji w katalogu.

### Źródła
- Wartości 3/3 i 1/3 pochodzą z pobrań narzędziem streszczającym; przed ewentualnym portem trzeba je ręcznie porównać z oryginałem KB4073119.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro, tylko odczyt):

## perf.sysmain

### Co zmienia
- Silnik zatrzymuje usługę bez wymuszania. Gdy zatrzymanie jest odrzucone (działają usługi zależne albo upłynął czas), apply kończy się błędem, a typ startu wraca do poprzedniego (`FailedRolledBack`). Na świeżej VM SysMain nie ma usług zależnych, więc ta ścieżka jest pokryta tylko testem jednostkowym, bez prawdziwej usługi. Przy upływie czasu usługa jest zwykle w stanie `StopPending`, więc przywrócenie typu startu się uda, ale ponowne uruchomienie usługi zwykle rzuci i wynik to raczej `FailedRollbackIncomplete` niż `FailedRolledBack` (uczciwy, nie sukces; nie sprawdzano na VM).

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro):
- Cykl wykonany cmdletami (nie silnikiem): `Set-Service -StartupType Disabled` -> Disabled (`Start` = 4), `Stop-Service` bez `-Force` -> Stopped, `Set-Service -StartupType Automatic` i uruchomienie -> Auto + Running, porównanie z baseline zgodne.

### Detekcja i undo
- Detekcja: tylko typ startu z API usług; `Disabled` -> `Applied`, każdy inny -> `NotApplied`, brak usługi -> `NotApplicable`. Stan „działa/zatrzymana” nie bierze udziału w detekcji, więc `Applied` nie dowodzi, że usługa stoi (to sprawdza przypadek VM).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): w tabeli usług MS: „No guidance”; korzyść nie jest zmierzona; zależne usługi mogą zablokować zatrzymanie, wtedy zmiana jest wycofywana.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `perf-sysmain`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (13:51, build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (212 zaliczonych / 0 błędów / 10 pominiętych na każdej VM; pominięte to wyłącznie `disk-hibernation`). Raporty lokalne, poza repozytorium.
Przypadek `perf-sysmain` (`Flow=Full`, przebieg `main`), Home i Pro identycznie:
- Sprawdzono: `detect-before` = `NotApplied`, `apply` = `Applied` (`requiresReboot` = false), `detect-after-apply` = `Applied`, `undo` = `Undone` (`finalState` = `NotApplied`), `detect-after-undo` = `NotApplied`. `CheckAfterApply` Passed (usługa `Stopped`, `StartMode` `Disabled`), `CheckAfterUndo` Passed (`State` i `StartMode` jak przed apply: `Running`/`Auto`). Stan końcowy = stan przed (snapshot `Services\SysMain\Start`).

## perf.vbs-hvci

### Co zmienia
- Skrypt (`script`) niczego nie zapisuje w rejestrze. Robi dwie rzeczy: `detect` odczytuje `Win32_DeviceGuard` (czy memory integrity działa), a `capture` odmawia zmiany (przed jakimkolwiek zapisem), gdy `Scenarios\HypervisorEnforcedCodeIntegrity\Locked` oznacza blokadę UEFI. `apply` i `undo` skryptu są no-opami (potrzebne, by operacja była „zmieniająca”, a `capture` w ogóle biegł) (wartość i klucz cofa silnik).
Silnik składa stan tweaka z wszystkich operacji, które biorą udział w detekcji (`StateAggregator.Aggregate`, `src/DSOptimizer.Core/Engine/StateAggregator.cs`): `Applied` tylko gdy każda operacja daje `Match`, `NotApplied` gdy żadna, w pozostałych przypadkach `Partial`. `ScriptOperation.Detect` (`src/DSOptimizer.Core/Operations/ScriptOperation.cs`) mapuje ostatnią linię `Applied`/`NotApplied`/`NotSupported` na `Match`/`Mismatch`/`NotSupported`, a `OperationFactory.Create` (`src/DSOptimizer.Core/Operations/OperationFactory.cs`) dodaje wpisy rejestru, usługi i skrypt do jednej listy. Wpis rejestru + skrypt z `detect` współistnieją więc w jednym tweaku, a przypadek „konfiguracja `Enabled` = 0, ale `SecurityServicesRunning` dalej zawiera 2” daje `Partial` (rejestr `Match`, skrypt `Mismatch`), czyli detekcja po zapisie ≠ `Applied`. Przy `requiresReboot=true` `TweakEngine.Apply` zwraca wtedy `PendingReboot` (`src/DSOptimizer.Core/Engine/TweakEngine.Apply.cs`), a po restarcie, gdy memory integrity przestaje działać, detekcja daje `Applied` i wpis w historii zmian przechodzi z `PendingReboot` w `Active` (`PromotePendingReboot`, `TweakEngine.cs`).
Przeniesienie całości do `script` nie było potrzebne, a kosztowałoby: reguła, że undo usuwa puste klucze utworzone przez apply ( `RegistryValueOperation.Restore`, `src/DSOptimizer.Core/Operations/RegistryValueOperation.cs`) działa tylko dla `registry[]`, więc skrypt musiałby sam kasować klucz, a rejestr szedłby przez PowerShell zamiast przez API C#.
Odmowa przy blokadzie UEFI wymaga operacji, której `Capture` może rzucić. `Capture` wpisu rejestru nie odmawia, a operacje „detect-only” nie są przechwytywane (`TweakEngine.Apply.cs`, `mutating`). Dlatego skrypt ma też `apply` i `undo` (obie to jednolinijkowe no-opy; `apply` biegnie już PO zapisie rejestru, więc odmowa tam byłaby rollbackiem, a nie odmową przed zmianą): wtedy jest operacją zmieniającą, silnik woła jego `capture` przed jakąkolwiek zmianą i błąd przerywa apply przed zapisem rejestru i journala.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18 (Home = Pro), Gen2:
- Wniosek: `original` dla `Enabled` = brak wartości i brak klucza (`<RemoveEntry>`). `CI\State\HVCIEnabled` nie nadaje się na sygnał detekcji (na świeżym systemie brak klucza), więc nie jest używany nawet jako `detectOnly`.

### Detekcja i undo
2. Realny stan (`script.detect`), w tej kolejności (zmiana z 2026-10-21):
   - Najpierw odczyt `Enabled` (helper `Get-DsoHvciEnabled`, .NET, widok 64-bit, tylko odczyt). Brak wartości, typ inny niż DWord albo wartość ≠ 0 → skrypt zwraca `NotApplied` i **nie pyta CIM**: bez konfiguracji `Enabled` = 0 to narzędzie niczego nie zastosowało, więc stan usługi nie ma znaczenia.
Wynik tweaka: `Applied` tylko gdy konfiguracja = 0 **i** memory integrity nie działa. Konfiguracja 0, a usługa jeszcze działa (przed restartem) → `Partial`; po zapisie z `requiresReboot=true` daje to wynik `PendingReboot`, po restarcie `Applied`. Brak konfiguracji (świeża VM, stan po cofnięciu, memory integrity włączone przez Windows) → `NotApplied`, niezależnie od `SecurityServicesRunning` (rejestr `Mismatch` + skrypt `Mismatch`). Tabela: świeży system `NotApplied`; po apply przed restartem (HVCI działa) `Partial`/`PendingReboot`; po restarcie `Applied`; po undo `NotApplied` (także zanim minie restart).
Historia: do 2026-10-21 skrypt pytał tylko CIM, więc „brak konfiguracji i nic nie działa” dawało `Partial` (rejestr `Mismatch` + skrypt `Match`) bez wpisu w historii zmian; GUI oferowało „Cofnij”, a skrypt `undo` słusznie odmawiał bez snapshotu (`UndoIncomplete`, kod CLI 4). Pomiar: 2026-10-21.
Apply na systemie, gdzie memory integrity nie działa (VM): zapis `Enabled` = 0 daje od razu `Applied` z flagą `requiresReboot`. Odmowa przy blokadzie: `capture` (tylko on; `apply` skryptu jest no-opem) czyta `Scenarios\HypervisorEnforcedCodeIntegrity\Locked` (API .NET, tylko odczyt): brak wartości albo DWORD 0 → `Unlocked`; DWORD 1 → błąd z komunikatem o blokadzie UEFI i wyłączeniu Secure Boot; każdy inny typ lub wartość → błąd (nie zgadujemy). Błąd `capture` przerywa apply przed jakąkolwiek zmianą (rejestru i journala), wynik `Failed`, nie sukces. Czy rejestrowe `Locked` = 1 zawsze odpowiada blokadzie w firmware, MS nie opisuje, dlatego odmowa jest ostrożna.
**Cofnięcie działa tylko po apply wykonanym tym narzędziem.** Bez wpisu w historii zmian (ścieżka „wartości domyślne z katalogu”) nie wiadomo, czy memory integrity było włączone, a `original` = `<RemoveEntry>` z VM jest prawdą tylko dla sprzętu bez HVCI (tam, gdzie HVCI jest domyślnie włączone, „domyślne” to `Enabled` = 1). Dlatego skrypt `undo` przy pustym `$Snapshot` kończy się błędem (komunikat: brak wpisu w historii zmian, nic nie zmieniono, ustaw ręcznie w Windows Security). Undo kolejność ma od końca (skrypt, potem rejestr; `OperationFactory.Create` dodaje rejestr przed skryptem), a `UndoFromDefaults` przerywa na pierwszym błędzie, więc `Enabled` zostaje nietknięte, a wynik to `UndoIncomplete` (kod CLI 4, `CliExitCode.Incomplete`), nie sukces.

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): wyłączenie obniża ochronę jądra; MS włącza memory integrity domyślnie na czystych instalacjach na zgodnym sprzęcie i zapowiada rozszerzenie na kolejne urządzenia (wpis Windows IT Pro Blog; data „od października 2026” pochodzi z doniesień prasowych, nie od Microsoftu); Windows Security pokaże ostrzeżenie; przy blokadzie UEFI pozycja odmawia, a wyłączenie wymaga wyłączenia Secure Boot.
- Wpływu na wydajność nie mierzono (wcześniej w programie: „pomiaru nie było”; od 2026-10-26 opis mówi, że Microsoft nie podaje zysku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `perf-vbs-hvci`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `perf-vbs-hvci` (`Flow=Reboot`, `Catalog=BuiltIn`) w `tests/vm/cases.psd1`: `Snapshot` wartości `Enabled`, stan początkowy i końcowy to brak wartości i brak klucza (`KeyAbsentAfterUndo`), `CheckAfterApply`/`CheckAfterUndo` z `Win32_DeviceGuard` (`Get-CimInstance` z `-ErrorAction Stop` i jawną kontrolą, że instancja nie jest `$null`). 
Przebieg VM z 2026-10-18 (13:51, stan sprzed poprawki detekcji z 2026-10-21: `detect-before` i `detect-after-undo` = `Partial`, dziś `NotApplied`, patrz niżej, build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba bez błędów (212 zaliczonych / 0 błędów / 10 pominiętych na każdej VM; pominięte to wyłącznie `disk-hibernation`). Raporty lokalne, poza repozytorium.
Przypadek `perf-vbs-hvci` (`Flow=Reboot`, przebieg `reboot-perf-vbs-hvci`, osobny przebieg od czystego checkpointu; testy na VM 16/16 na Home i Pro), Home i Pro identycznie:
- Sprawdzono: `detect-before` = `Partial` (brak wartości `Enabled`, memory integrity nie działa), `apply` = `Applied` (`requiresReboot` = true), `detect-after-apply` = `Applied`, **prawdziwy restart** (potwierdzony), `detect-after-reboot` = `Applied`, `undo` = `Undone` (`requiresReboot` = true, `finalState` = `Partial`), `detect-after-undo` = `Partial`. `CheckAfterApply` i `CheckAfterUndo` Passed (konfiguracja oraz `Win32_DeviceGuard.SecurityServicesRunning` bez 2); klucz `HypervisorEnforcedCodeIntegrity` utworzony przez apply nie istnieje po undo.
Przebieg po poprawce detekcji (2026-10-21, `Flow=Reboot`): `detect-before` = `NotApplied`, `apply` = `Applied`, po restarcie `Applied`, `undo` = `Undone`, `detect-after-undo` = `NotApplied`, kod 0.
**Realny stan nietestowany na VM:** na świeżej VM Gen2 memory integrity nie działa (`VirtualizationBasedSecurityStatus` = 0). Przypadek VM sprawdza więc konfigurację (zapis, restart, undo, zniknięcie klucza) oraz to, że `Win32_DeviceGuard` dalej nie raportuje 2 w `SecurityServicesRunning`. Scenariusz „konfiguracja wyłączona, memory integrity jeszcze działa” (`PendingReboot`, potem `Applied` po restarcie), odmowę przy `Locked` = 1 i detekcję z różnych tablic `SecurityServicesRunning` pokrywają testy jednostkowe, bez prawdziwego polecenia (`PerfVbsHvciTests`). Nie sprawdzono: czy VBS wystartuje po włączeniu na VM Gen2, zachowanie przy prawdziwej blokadzie UEFI, skutek na sprzęcie z działającym memory integrity.

## ux.classic-context-menu

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: `HKU\<SID>\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}` **brak klucza**, `...\InprocServer32` **brak klucza** (Home i Pro identycznie).

### Detekcja i undo
- Po aktualizacji z wersji do 4.0.8 zastosowana pozycja ma stan `Partial`. Ponowne zastosowanie dopisuje drugi klucz i jego stan sprzed zmiany do tego samego wpisu journala, a undo usuwa oba klucze. Undo bez ponownego zastosowania też przywraca stan sprzed pierwszej zmiany. Pilnują tego testy silnika z rejestrem w pamięci.
- Obserwacja z pomiaru skryptem na VM (sam klucz `{86ca…}`): po cofnięciu `{86ca…}` i `InprocServer32` zostały usunięte, a po restarcie Eksploratora wróciło menu Windows 11. Ich usunięcie przez silnik potwierdził przypadek VM 2026-10-21 na Home i Pro (sekcja „Test VM”).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): DSOptimizer sam Eksploratora nie restartuje (restart to pozycja `tools.restart-explorer`); wpisy w HKCU przesłaniają rejestrację menu Windows 11 dla tego konta, a cofnięcie przywraca stan sprzed zmiany.

### Test VM
Od wersji 4.0.9 przypadek `ux-classic-context-menu` sprawdza oba klucze: stan po apply, `KeyAbsentAfterUndo` dla `{86ca…}`, `{51668040…}` i ich podkluczy `InprocServer32`, `NotWrittenTo` dla HKCU Administratora. Przebieg z dwoma kluczami nie był jeszcze wykonany; przebiegi niżej dotyczą samego klucza `{86ca…}`.
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `ux-classic-context-menu`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `ux-classic-context-menu` (`Flow=Full`) w `tests/vm/cases.psd1`: `KeyAbsentAfterUndo` dla `{86ca…}` i `{86ca…}\InprocServer32` (w `HKU\{UserSid}\…`), `NotWrittenTo` dla HKCU Administratora. Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Silnik po undo usunął oba klucze utworzone przez apply: `{86ca…}\InprocServer32` i `{86ca…}` (`KeyAbsentAfterUndo`). Po apply niezależny odczyt widział pustą wartość domyślną (`Exists`, `String`, dane puste), a detekcja `Applied`; po undo brak klucza i detekcja `NotApplied` (pusta wartość domyślna i brak klucza są rozróżniane). HKCU Administratora bez zmian.

### Obserwacja skutku
- **Pro** z nowszym menu (`DSO-EN-Pro`, EditionID `Professional`), 2026-12-28, build 26300.10251. Metoda: prawy klik na pulpicie i na pliku na pulpicie w sesji `dso`, zrzut ekranu i klasy okien, odczyt rejestru przy każdym stanie. Klucz `{86ca…}` zapisany przez DSOptimizer 4.0.8, klucz `{51668040…}` dopisany ręcznie. Wynik na pulpicie i na pliku taki sam: sam `{86ca…}` = dalej menu Windows 11, także po restarcie Eksploratora i po ponownym zalogowaniu; oba klucze przed restartem Eksploratora = menu Windows 11, po restarcie = klasyczne menu (`#32768`); sam `{51668040…}` po restarcie = klasyczne menu; bez kluczy = menu Windows 11.
- **Home** ze starszym menu (`DSO-PL-Home`, EditionID `Core`, „Pokaż więcej opcji”), 2026-12-28, build 26300.10251: sam klucz `{86ca…}` po ponownym zalogowaniu = klasyczne menu na pulpicie.
- **Pro** (`DSO-EN-Pro`), 2026-12-27, build 26300.9457: po restarcie Eksploratora klasyczne menu daje sam `{86ca…}` i oba klucze razem.
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9, **tylko starsze menu** („Show more options” / „Pokaż więcej opcji”). Wynik na pulpicie i na pliku: menu Windows 11 → klasyczne menu → po cofnięciu znowu menu Windows 11, za każdym razem po restarcie Eksploratora. Po aktualizacji z 4.0.8 pozycja pokazuje „częściowo”, a cofnięcie i ponowne zastosowanie nie zostawiają kluczy.
- **Home** (`DSO-26H2-Home`, EditionID `Core`), 2026-10-21. Metoda: prawy klik na pulpicie w sesji `dso` po restarcie Eksploratora, odczyt klasy otwartego okna menu. Wynik: z kluczem prawy klik na pulpicie otwiera okno klasy `#32768` (menu Win32); bez klucza otwiera się `Microsoft.UI.Content.PopupWindowSiteBridge` (menu Windows 11). Po cofnięciu (oba klucze usunięte) i restarcie Eksploratora wraca menu Windows 11.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-10-21. Ta sama metoda i ten sam wynik.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-11-01, build 26300.9457. Metoda: zwykły plik `.txt` na pulpicie konta `dso`, prawy klik na jego ikonie po restarcie Eksploratora, odczyt klas nowych okien (zrzut potwierdza menu pliku: „Otwórz”, „Edytuj”, „Właściwości”). Wynik: przed zmianą otwierają się okna `Microsoft.UI.Content.PopupWindowSiteBridge` (menu Windows 11); z kluczem otwiera się okno klasy `#32768` (klasyczne menu Win32); po cofnięciu (oba klucze usunięte) i restarcie Eksploratora wraca menu Windows 11.
- **Pro** i **Home** (`DSO-26H2-Pro`, EditionID `Professional`, i `DSO-26H2-Home`, EditionID `Core`), 2026-11-01, build 26300.9457, sesja `dso`. Metoda: zwykły plik `.txt` w folderze `dso-menu` w Dokumentach (nie na pulpicie) otwartym w oknie Eksploratora oraz zwykły plik `.txt` na pulpicie, prawy klik na ikonie pliku, odczyt klas nowych okien (zrzuty potwierdzają menu pliku: „Otwórz”, „Edytuj”, „Właściwości”). Stan przed zmianą i z kluczem (po restarcie Eksploratora). Wynik w obu edycjach identyczny: prawy klik na pliku w oknie Eksploratora i na pulpicie otwiera przed zmianą okna `Microsoft.UI.Content.PopupWindowSiteBridge` (menu Windows 11), a z kluczem okno klasy `#32768` (klasyczne menu Win32). Cofnięcie na tych dwóch edycjach tym pomiarem nie było powtarzane (obserwacja po cofnięciu: wiersze wyżej). Nie sprawdzono prawego kliknięcia na pustym miejscu w folderze ani na folderze.

## ux.game-dvr-policy

### Co zmienia
**Zmiana semantyki względem poprzedniej wersji:** `ux_gamedvr` w poprzedniej wersji było przełącznikiem użytkownika (klucze HKCU). Alias wskazuje teraz na tę pozycję, czyli politykę maszynową dla wszystkich użytkowników. Odpowiednik użytkownika (`GameDVR_Enabled`) nie został zportowany (patrz `ux.game-dvr.md`: brak źródła MS).

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18:

### Ryzyka i ostrzeżenia
- **Nie testowano**, czy polityka jest egzekwowana na 26H2 Home/Pro (VM tylko odczytała stan domyślny); test VM sprawdzi zapis, detekcję i czysty undo, nie zmianę zachowania systemu.
- Zysku w grach nie mierzono (opis w programie od 2026-10-26 o nim nie mówi; wcześniej: „Zysku w grach nie zmierzono”).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadki `ux-game-dvr-policy-prev-value`, `ux-game-dvr-policy`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba **Passed**. Raporty lokalne, poza repozytorium; w przebiegu `main` testy na VM zaliczyły 140, 0 błędów, 10 pominiętych (Home i Pro identycznie).
Dwa przypadki `Flow=Full` (przebieg `main`), Home i Pro, w obu: `detect-before` = `NotApplied`, `apply` kod 0, `detect-after-apply` = `Applied`, `undo` kod 0, `detect-after-undo` = `NotApplied`, `SnapshotDiff` pusty.
- `ux-game-dvr-policy` (brak `AllowGameDVR` przed apply, `SnapshotBefore` `Exists=false`): oczekiwanie przypadku (Pester zielony) = po undo klucz `...\Policies\Microsoft\Windows\GameDVR` nie istnieje, a `...\Policies\Microsoft\Windows` zostaje; po apply `AllowGameDVR` = DWORD 0.
- `ux-game-dvr-policy-prev-value` (`AllowGameDVR` = DWORD 1 przed apply, `SnapshotBefore` `Exists=true`): undo przywraca 1 ze snapshotu (`SnapshotDiff` pusty), a nie usuwa wartości; klucze `GameDVR` i `Windows` zostają.
- **Nie sprawdzono:** czy polityka jest egzekwowana na 26H2 Home/Pro (Game Bar, nagrywanie, komunikat „zarządzane przez organizację”); VM sprawdza tylko zapis, detekcję i czysty undo.

## ux.game-dvr

### Co zmienia
- Znaczenie „0 = nagrywanie w tle wyłączone” pochodzi wyłącznie z odpowiedzi na Microsoft Q&A (hint, nie wiadomo, czy autor jest pracownikiem MS). Skutek nie był mierzony na VM.

### Źródła
- https://learn.microsoft.com/en-us/answers/questions/443550/my-xbox-game-bar-automatically-disabled-and-doesnt – hint (Microsoft Q&A), dostęp 2026-10-17: `GameDVR_Enabled` 1 = włączone.
- https://raw.githubusercontent.com/ChristitusTech/winutil/main/config/tweaks.json – hint, dostęp 2026-10-17 (brak wpisu GameDVR).

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18, konto `dso`:

### Test VM
Nie dotyczy (nieportowane): pozycji nie ma w katalogu, więc nie było przypadku VM.

## ux.menu-delay

### Co zmienia
Wartość docelowa `"10"` pochodzi z poprzedniej wersji (`ux_menu`). Dokumentacja MS (archiwum TechNet) opisuje wartość tylko jako „milisekundy w zapisie dziesiętnym”, domyślnie 400, **bez podania dolnej i górnej granicy zakresu**. Źródło MS nie potwierdza więc, że `10` jest „właściwą” wartością; to świadomy wybór (praktycznie natychmiastowe podmenu, a niezerowe, bo wartość 0 bywa opisywana jako przyczyna przypadkowych otwarć podmenu – hint). WinUtil (hint) używa 200. Zmiana wartości to zmiana jednego pola w `ux.json`.

### Źródła
- https://raw.githubusercontent.com/ChristitusTech/winutil/main/config/tweaks.json – hint (WinUtil: 200, String, original 400), dostęp 2026-10-17.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18, konto `dso`:

### Ryzyka i ostrzeżenia
- Część aplikacji Win32 może ignorować wartość (hint).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `ux-menu-delay`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM z 2026-10-18 (build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba **Passed**. Raporty lokalne, poza repozytorium; w przebiegu `main` testy na VM zaliczyły 140, 0 błędów, 10 pominiętych (Home i Pro identycznie).
Przypadek `ux-menu-delay` (`Flow=Full`, przebieg `main`), Home i Pro:
- Sprawdzono: `detect-before` = `NotApplied` (Setup ustawił `MenuShowDelay` = `"250"`, inaczej niż `original` `"400"`), `apply` kod 0, `detect-after-apply` = `Applied`, `undo` kod 0, `detect-after-undo` = `NotApplied`. `SnapshotBefore` zawiera `HKU\<SID>\Control Panel\Desktop\MenuShowDelay` String `"250"`, a `SnapshotDiff` (przed vs. po undo) jest pusty, więc undo przywróciło wartość ze snapshotu, nie z fallbacku `"400"`. Snapshot po apply = `"10"`. `NotWrittenToDiff` pusty: apply nie ruszył `HKCU` konta Administrator.
- Check: brak (pozycja rejestrowa). Restartu nie było (niewymagany w katalogu).
- W tym przebiegu nie sprawdzono czasu otwierania menu (przypadek sprawdza tylko zapis, detekcję i undo wartości); czas zmierzono osobno, niżej.

### Obserwacja skutku
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251. Metoda: wartość opóźnienia odczytana z systemu (`SystemParametersInfo`) i czas otwarcia podmenu po najechaniu, w sesji `dso`, przed zmianą i po każdym kroku. Wynik na obu taki sam: przed zmianą, po zastosowaniu i po restarcie Eksploratora system dalej podaje 400 ms, a zmierzone podmenu otwierało się po 412–429 ms; po wylogowaniu i ponownym zalogowaniu system podaje 10 ms, a podmenu otwiera się po 32 ms.

## ux.taskbar-end-task

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: `TaskbarEndTask` **brak wartości** (wyłączone), klucz `TaskbarDeveloperSettings` **brak** (Home i Pro identycznie). Przełącznik w Ustawieniach przełączony tam i z powrotem zostawia wartość jawną `0` zamiast braku.

### Detekcja i undo
- Obserwacja z pomiaru skryptem na VM: po cofnięciu i restarcie Eksploratora pozycja znika z menu przycisku. W teście klucz założył wcześniej przełącznik Ustawień, więc usunięcia samego klucza przez cofnięcie nie obserwowano; dowiódł tego przypadek VM 2026-10-21 na Home i Pro (sekcja „Test VM”).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): DSOptimizer sam Eksploratora nie restartuje (restart to pozycja `tools.restart-explorer`); uwaga o utracie danych opisuje zakończenie procesu, nie pomiar.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `ux-taskbar-end-task`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `ux-taskbar-end-task` (`Flow=Full`) w `tests/vm/cases.psd1`: `KeyAbsentAfterUndo` dla `TaskbarDeveloperSettings` (w `HKU\{UserSid}\…`), `NotWrittenTo` dla HKCU Administratora. Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Klucz `TaskbarDeveloperSettings` utworzony przez apply po undo nie istnieje (`KeyAbsentAfterUndo`), HKCU Administratora bez zmian.

### Obserwacja skutku
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9: po restarcie Eksploratora pozycja jest w menu przycisku programu, po cofnięciu i kolejnym restarcie znika.
- **Home** (`DSO-26H2-Home`, EditionID `Core`), 2026-10-21. Metoda: menu przycisku programu na pasku zadań w sesji `dso` po restarcie Eksploratora, odczyt pozycji menu. Wynik: z `TaskbarEndTask`=1 menu przycisku ma pozycję „Zakończ zadanie”; po cofnięciu i restarcie Eksploratora pozycji nie ma.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-10-21. Ta sama metoda i ten sam wynik.
