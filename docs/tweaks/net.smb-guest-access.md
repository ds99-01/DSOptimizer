# net.smb-guest-access – Zezwól na logowanie gościa do udziałów sieciowych

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie, w ograniczonym zakresie. Mechanizm jest udokumentowany przez Microsoft (`Set-SmbClientConfiguration -EnableInsecureGuestLogons`, polityka „Enable insecure guest logons”), ale MS wprost odradza włączanie gościa. Pozycja obniża zabezpieczenia komputera, więc ostrzeżenia opierają się na dokumentacji MS. Opis z poprzedniej wersji („komputery widoczne w sieci”) nie wchodzi: MS nie łączy dostępu gościa z widocznością komputerów w LAN. Ustawienia gościa i podpisywania są osobnymi pozycjami (`net.smb-signing-client-off`); usługi odnajdywania, NetBIOS, profil sieci i strona serwera SMB nie wchodzą (brak dowodu MS, że są potrzebne).

## Co zmienia
- Rejestr (`registry[]`, zapis przez API C#): `HKLM\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters`, wartość `AllowInsecureGuestAuth`, **DWord**, `1`. `scope=machine`, bez `requiresReboot` (zapis przez API rejestru jest widoczny w `Get-SmbClientConfiguration` bez restartu: potwierdził przebieg VM 2026-10-18, zob. „Test VM”). Ścieżkę i typ ustalił odczyt na VM po zmianie oficjalnym cmdletem `Set-SmbClientConfiguration -EnableInsecureGuestLogons` (MS Learn nie podaje klucza, zob. Źródła).
- Skrypt (`script.detect`): tylko odczyt, `Get-SmbClientConfiguration`, wartość logiczna `EnableInsecureGuestLogons`. Skrypt niczego nie zapisuje.
- Nie dotyka: polityk (`Software\Policies\...`), `RequireSecuritySignature`, usług odnajdywania, NetBIOS, profilu sieciowego, serwera SMB.

### Decyzja: `registry[]` + `script.detect`, a nie sam skrypt
Stan pozycji składa się z dwóch odczytów. Wpis rejestru to to, co narzędzie zapisało (i co potrafi cofnąć), a odczyt cmdletu to stan efektywny. `Applied` jest tylko wtedy, gdy oba się zgadzają, `NotApplied`, gdy żaden, a rozjazd daje `Partial`. Apply, po którym stan nie jest `Applied`, nie jest zgłaszany jako sukces (rejestr wycofany). Zachowanie pod faktyczną polityką (np. Group Policy) nie zostało sprawdzone: jeśli `Get-SmbClientConfiguration` nie uwzględnia polityki, pozycja może pokazać zgodność mimo polityki. Zmierzono tylko wpływ jednej wartości polityki na odczyt cmdletu (zob. „Detekcja i undo”), nie sprawdzono pozycji na VM z ustawioną polityką.

## Źródła
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/enable-insecure-guest-logons-smb2-and-smb3 – MS Learn, dostęp 2026-10-18 (ms.date 2025-08-13): domyślnie klient SMB2/3 nie pozwala na gościa; włączenie: polityka „Enable insecure guest logons” albo `Set-SmbClientConfiguration -EnableInsecureGuestLogons $true -Force`; ostrzeżenia: spoofed server bez monitu o poświadczenia, ransomware, ataki AitM, „We recommend that you don't enable insecure guest logons”, „Guest logons don't support standard security features such as SMB signing and SMB encryption”. Strona **nie podaje** nazwy ani ścieżki klucza rejestru i nie mówi, jaki jest stan domyślny Windows 11 Home.
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/smb-signing – MS Learn, dostęp 2026-10-18: „Requiring SMB signing also disables guest access to shares. In these cases, you must disable SMB signing manually to restore access for guest accounts.”
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/smb-security-hardening – MS Learn, dostęp 2026-10-18: Windows 11 Pro domyślnie nie pozwala na gościa; podpisywanie wymagane domyślnie od 24H2.
- https://learn.microsoft.com/en-us/powershell/module/smbshare/set-smbclientconfiguration?view=windowsserver2025-ps – MS Learn, dostęp 2026-10-18: parametr `-EnableInsecureGuestLogons` (Boolean).
- https://learn.microsoft.com/en-us/troubleshoot/windows-client/networking/access-denied-access-smb-file-share – MS Learn, dostęp 2026-10-18 (ms.date 2026-07-09): „Do not re-enable insecure guest logons as a fix except as a temporary, risk-accepted workaround”.
- Odczyt VM 26H2 Home i Pro, 2026-10-18: nazwa i typ wartości w rejestrze, domyślne odczyty, brak restartu.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, build 26300.9457, 2026-10-18:

| Odczyt | Home | Pro |
|---|---|---|
| `Get-SmbClientConfiguration`: `EnableInsecureGuestLogons` | **True** | **False** |
| `Get-SmbClientConfiguration`: `RequireSecuritySignature` | True | True |
| `Parameters\AllowInsecureGuestAuth` w rejestrze | brak wartości | brak wartości |
| `Policies\Microsoft\Windows\LanmanWorkstation` | klucz nie istnieje | klucz nie istnieje |

Klucz `LanmanWorkstation\Parameters` istnieje na obu edycjach. Wniosek: wartość domyślna zależy od edycji, a nie od wartości w rejestrze (jej brak oznacza „domyślną edycji”). Na Home ustawienie `EnableInsecureGuestLogons` jest domyślnie True, na Pro False; przy wymaganym podpisywaniu (True na obu) połączenie z gościem i tak jest wg MS blokowane. Wynik MS „Home nie wymaga podpisywania” nie potwierdził się: podpisywanie jest wymagane na obu (zob. `net.smb-signing-client-off`).

`Set-SmbClientConfiguration -EnableInsecureGuestLogons $x -Force` zapisuje **DWORD `AllowInsecureGuestAuth`** (1/0) w `LanmanWorkstation\Parameters`, nie dotyka Policies, a zmiana zapisana tym cmdletem była od razu widoczna w `Get-SmbClientConfiguration` (bez restartu). Przywrócenie cmdletem zostawia jawny DWORD tam, gdzie wcześniej wartości nie było (Home: 1, Pro: 0), dlatego cofnięcie narzędzia używa snapshotu i usuwa wartość, zamiast ustawiać ją jawnie.

## Detekcja i undo
Stan składa się z dwóch sygnałów (zob. „Decyzja”), oba logiczne, bez parsowania tekstu zależnego od języka:
1. Konfiguracja (`registry[]`): `AllowInsecureGuestAuth` = DWORD 1 → `Match`; brak wartości, 0 albo inny typ → `Mismatch`.
2. Stan efektywny (`script.detect`): `EnableInsecureGuestLogons -eq $true` → `Applied`, `$false` → `NotApplied`. Błąd cmdletu albo odpowiedź, która nie jest wartością logiczną (`$null`, tekst, liczba), kończy skrypt błędem → stan `Unknown`, nigdy `Applied`.

Wynik na świeżym systemie (nie błąd, tylko konsekwencja domyślnych edycji):
- **Pro**: rejestr `Mismatch` + cmdlet `False` → `NotApplied`; po apply `Applied`.
- **Home**: rejestr `Mismatch` (brak wartości) + cmdlet `True` → **`Partial`**. To uczciwy wynik: ustawienie `EnableInsecureGuestLogons` jest już True (domyślne Home), ale konfiguracja nie jest zapisana jawnie przez to narzędzie, a przy wymaganym podpisywaniu połączenie z gościem i tak jest blokowane. Apply zapisuje 1 i daje `Applied`; undo wraca do `Partial`.
- Polityka przesłaniająca rejestr (rejestr 1, cmdlet `False`) → `Partial`. To założenie projektu, że cmdlet pokazuje wartość efektywną; sprawdzają je tylko testy jednostkowe na modelu. Ten scenariusz nie był zmierzony na VM.
- **Obserwacja z VM (2026-10-18, Pro):** wartość polityki `HKLM\SOFTWARE\Policies\Microsoft\Windows\LanmanWorkstation\AllowInsecureGuestAuth` (DWORD) zmienia odczyt cmdletu: `EnableInsecureGuestLogons` False przed → **True** po zapisie polityki = 1 → False po jej usunięciu; na Home True przez cały czas (domyślnie True). Polityka wpływa więc na widok cmdletu niezależnie od `Parameters\AllowInsecureGuestAuth`. Wniosek (bez osobnego pomiaru): przy polityce 1 i braku wartości w `Parameters` stan to `Partial` (jak na świeżym Home), a nie `Applied`.

Undo: silnik przywraca `AllowInsecureGuestAuth` ze snapshotu z journala (poprzednia wartość albo jej brak); gdy wartości nie było, usuwa ją (`<RemoveEntry>`), a klucz `Parameters` istniał przed apply i zostaje. `original` w katalogu = `<RemoveEntry>`.

**Bez wpisu w historii zmian** (undo z wartości domyślnych) pozycja usuwa wartość `AllowInsecureGuestAuth`, czyli wraca wartość domyślna edycji (Home: `EnableInsecureGuestLogons` True, Pro: False). Nie obniża to ochrony poniżej stanu domyślnego Windows. Powrót do wartości domyślnej po usunięciu wpisu potwierdził przebieg VM 2026-10-18, ale dowód rozróżniający jest tylko na Pro, bo na Home zarówno brak wartości, jak i wartość 1 dają odczyt True. **Nie sprawdzono:** zachowania apply/undo pod polityką Group Policy ani po restarcie (zmierzony został tylko wpływ polityki na odczyt cmdletu, opisany wyżej).

## Ryzyka i ostrzeżenia
- `risk=caution`. Ostrzeżenia w katalogu: „Microsoft odradza tę zmianę: fałszywy serwer w sieci może przejąć połączenie bez pytania o hasło.” oraz „Dane przesyłane w ten sposób nie są szyfrowane.” Uwaga w katalogu: „Bez pozycji „Nie wymagaj podpisywania SMB po stronie klienta” Windows zwykle zablokuje gościa.”
- Podstawa – cytaty MS: „enabling guest logons can pose a security threat” – podstawiony serwer (spoofed server) bez monitu o poświadczenia, ransomware, AitM; „We recommend that you don't enable insecure guest logons.”; „Guest logons don't support standard security features such as SMB signing and SMB encryption”.
- Na Windows 11 24H2 Pro/Enterprise/Education samo zezwolenie na gościa nie wystarcza: „Requiring SMB signing also disables guest access to shares”. Na świeżym 26H2 podpisywanie klienta jest wymagane na Home i Pro (odczyt VM), więc do połączenia z gościem potrzebna jest też `net.smb-signing-client-off`. Druga potrzebna pozycja osłabia ochronę jeszcze bardziej.
- Brak obietnicy widoczności komputerów w LAN. Preferowane rozwiązanie wg MS: poświadczenia.
- Na Home pozycja początkowo wyświetla `Partial` (zob. Detekcja).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-18. Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied` (DWORD 1), po cofnięciu `NotApplied`. Home: przed zmianą `Partial`, po zastosowaniu `Applied`, po cofnięciu `Partial` (powód w „Detekcja i undo”). Stan końcowy był taki jak przed zmianą: wartości nie ma, klucz `Parameters` został.
- Zapis w rejestrze widać w `Get-SmbClientConfiguration` od razu, bez restartu, a po usunięciu wartości cmdlet wraca do domyślnej edycji. Dowodzi tego wynik na **Pro** (False przed zmianą, True po zastosowaniu, False po cofnięciu). Na Home odczyt był True w każdym stanie, więc sam niczego nie dowodzi.
- Skutek w sieci lokalnej: **Skipped** na każdej wersji (brak sieci i serwera SMB na VM).
- **Nietestowane na VM: brak sieci i serwera SMB.** Nie sprawdzono: skutku w LAN (połączenie z gościem, widoczność komputerów), trwałości po restarcie oraz zachowania samej pozycji (apply/undo/detekcji) pod polityką Group Policy.
