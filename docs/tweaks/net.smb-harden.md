# net.smb-harden – Wyłącz logowanie gościa i wymagaj podpisywania SMB

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: ostrożnie, w ograniczonym zakresie. Dotyczy tylko klienta SMB. Akcja ustawia dwa ustawienia klienta SMB na wartości, które Microsoft podaje jako bezpieczne: niezabezpieczone logowanie gościa wyłączone, podpisywanie wymagane. Pozycja `lan_panic` z poprzedniej wersji robiła więcej (wszystkie profile sieci na Public, zatrzymanie usług odnajdywania, NetBIOS), czego Microsoft nie opisuje jako utwardzania, więc tego nie przenosimy.

Akcja nie ma detekcji, journala ani undo. Jedynym dowodem skutku jest **odczyt zwrotny** w samym skrypcie: gdy nie zgadza się z oczekiwanym, skrypt kończy się kodem ≠ 0 i silnik zwraca `Failed` z komunikatem, a nie zielone `Executed`.

## Co zmienia
- Skrypt (PowerShell 5.1) wywołuje `Set-SmbClientConfiguration -EnableInsecureGuestLogons $false -RequireSecuritySignature $true -Force`, a potem czyta z `Get-SmbClientConfiguration` wartości logiczne `EnableInsecureGuestLogons` i `RequireSecuritySignature`.
- Skutek w rejestrze (zmierzony na VM po tym samym cmdlecie): DWORD `AllowInsecureGuestAuth` = 0 i `RequireSecuritySignature` = 1 w `HKLM\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters`. Zapisuje je cmdlet; skrypt nie dotyka rejestru bezpośrednio.
- Odczyt zwrotny: obie wartości muszą być typu bool i równe oczekiwanym (gość `False`, podpisywanie `True`). Brak wartości logicznej (błąd cmdletu, `$null`, tekst) albo rozjazd = wyjątek, kod wyjścia 1 i komunikat („Odczyt zwrotny nie zgadza się z oczekiwanym: …”).
- Nie dotyka: serwera SMB (`Set-SmbServerConfiguration`), usług odnajdywania (`fdPHost`, `FDResPub`, `SSDPSRV`), NetBIOS, profilu sieci, polityk.

## Źródła
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/smb-signing – MS Learn, dostęp 2026-10-18: `Set-SmbClientConfiguration -RequireSecuritySignature $true` („Control SMB signing behavior”), weryfikacja `Get-SmbClientConfiguration`. Strona mówi, że Windows 11 24H2 Home nie wymaga podpisywania.
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/smb-security-hardening – MS Learn, dostęp 2026-10-18: od Windows 11 24H2 wszystkie połączenia SMB muszą być domyślnie podpisane (bez rozróżnienia edycji). **Teksty Microsoftu są sprzeczne co do Home; zmierzone dane wygrywają** (zob. niżej).
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/enable-insecure-guest-logons-smb2-and-smb3 – MS Learn, dostęp 2026-10-18: „Windows disables insecure guest logons by default” (Windows 11 Pro/Enterprise/Education), „We recommend that you don't enable insecure guest logons.”
- https://learn.microsoft.com/en-us/powershell/module/smbshare/set-smbclientconfiguration?view=windowsserver2025-ps – MS Learn, dostęp 2026-10-18: `-EnableInsecureGuestLogons`, `-RequireSecuritySignature`, `-Force`.
- https://learn.microsoft.com/en-us/previous-versions/windows/it-pro/windows-10/security/threat-protection/security-policy-settings/microsoft-network-client-digitally-sign-communications-always – MS (archiwum), dostęp 2026-10-18: „Best practice: Enable Microsoft network client: Digitally sign communications (always)”.
- Odczyt VM 26H2 Home i Pro, 2026-10-18.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, build 26300.9457, 2026-10-18:

| Odczyt | Home | Pro |
|---|---|---|
| `EnableInsecureGuestLogons` (`Get-SmbClientConfiguration`) | **True** | **False** |
| `RequireSecuritySignature` (`Get-SmbClientConfiguration`) | True | True |
| `Parameters\AllowInsecureGuestAuth` w rejestrze | brak wartości | brak wartości |
| `Parameters\RequireSecuritySignature` w rejestrze | brak wartości | brak wartości |

Wniosek dla tej akcji: na **Pro** stan docelowy (gość False, podpisywanie True) jest już stanem domyślnym, więc akcja tylko zapisuje jawne wartości w rejestrze. Na **Home** podpisywanie też jest już True, więc jedyną realną zmianą jest wyłączenie gościa (z True na False): to zaostrzenie względem domyślnego stanu Home, nie jego przywrócenie. Zdanie z MS Learn, że Home nie wymaga podpisywania, **nie potwierdziło się** na VM (jest też sprzeczne z „SMB security hardening”).

## Detekcja i undo
Brak detekcji (`kind=action`): w UI nie ma wiersza stanu, a ponowne uruchomienie zawsze wykonuje zapis i odczyt zwrotny. Jedyny dowód skutku to kod wyjścia i komunikat, np. „Klient SMB: EnableInsecureGuestLogons = False, RequireSecuritySignature = True (odczyt zwrotny zgodny).”.

**Brak cofnięcia** (z założenia, brak journala). Ręcznie, oficjalnym cmdletem Microsoftu, np. `Set-SmbClientConfiguration -EnableInsecureGuestLogons $true -RequireSecuritySignature $false -Force` (tylko dla wartości, które chcesz przywrócić; domyślne wartości edycji są w tabeli wyżej). Cmdlet zostawia jawne DWORD-y w rejestrze (zmierzone na VM: po `Set-SmbClientConfiguration` wartość nie wraca do „brak wartości”).

**Współdziałanie z `net.smb-guest-access` i `net.smb-signing-client-off`** (tweaki z journalem, ten sam klucz rejestru): akcja nadpisuje ich stan. Jeśli któryś był zastosowany, jego późniejsze cofnięcie przywróci snapshot z journala sprzed jego zastosowania (poprzednią wartość albo brak wartości), czyli zdejmie utwardzenie. Silnik tego nie wykrywa; ostrzeżenie w katalogu mówi o tym wprost.

## Ryzyka i ostrzeżenia
- `risk=caution`. Ostrzeżenia (zgodne z polem `warnings` w katalogu): „Stare NAS-y i dyski sieciowe bez podpisywania albo wpuszczające tylko gościa mogą przestać się łączyć.” oraz „Późniejsze cofnięcie pozycji logowania gościa albo podpisywania SMB zdejmie to zabezpieczenie.”
- Brak cofnięcia; polecenie do ręcznego cofnięcia jest w „Detekcja i undo”. Akcja nadpisuje też stan pozycji SMB zastosowanych wcześniej.
- Microsoft: „Windows disables insecure guest logons by default” oraz „We recommend that you don't enable insecure guest logons.” Na Home wyłączenie gościa jest zmianą względem stanu domyślnego.
- Podpisywanie jest już True na obu edycjach, ale jego wymuszenie może zablokować połączenia z urządzeniami bez podpisywania (`STATUS_INVALID_SIGNATURE`, „security policies block unauthenticated guest access”).
- Zakres to tylko klient SMB.
- Zachowanie pod polityką (GPO) niesprawdzone, także na VM. Akcja ma kończyć się `Failed`, gdy odczyt zwrotny się nie zgadza, ale nie sprawdzono, czy `Get-SmbClientConfiguration` uwzględnia politykę podpisywania; jeśli nie, akcja może zgłosić `Executed` mimo polityki, która nadal przesłania to ustawienie. Politykę logowania gościa cmdlet uwzględnia (odczyt na Pro w `net.smb-guest-access.md`).
- Skutek w sieci lokalnej nie jest zmierzony.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-18, Home i Pro: akcja zakończyła się `Executed` ze zgodnym odczytem zwrotnym. Osobny odczyt, niezależny od skryptu akcji, pokazał gościa `False` i podpisywanie `True`, a w rejestrze DWORD-y 0 i 1.
- Po teście wartości przywrócono i odczyt cmdletu zgadzał się z domyślną edycji (Home: gość True, Pro: False; podpisywanie True). Ten odczyt nie dowodzi jednak, że do wartości domyślnych wraca się przez samo usunięcie DWORD-ów, bo wcześniej ustawiono je cmdletem. Mocniejszy dowód dają `net.smb-guest-access` (Pro) i `net.smb-signing-client-off` (Home i Pro).
- **Nietestowane na VM: brak sieci i serwera SMB.** Nie sprawdzono: połączeń z serwerem wymagającym lub niewspierającym podpisywania, połączeń z gościem, zachowania pod polityką.
