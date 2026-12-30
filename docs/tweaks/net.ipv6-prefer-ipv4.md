# net.ipv6-prefer-ipv4 – Preferuj IPv4 przed IPv6

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie. Wartość 0x20 jest wprost udokumentowana przez MS jako „Prefer IPv4 over IPv6” i polecana zamiast wyłączania IPv6. Skutek sieciowy (kolejność adresów w ruchu) nie jest mierzony, bo VM nie mają sieci. Pełne wyłączenie to osobna pozycja `net.ipv6-disable`.

## Co zmienia
- `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters`, wartość `DisabledComponents`, **DWord**: brak -> `0x20` (32). `scope=machine`, zapis przez API rejestru w C#, bez skryptu.
- Wg MS wartość to maska bitów; 0x20 = tylko bit PreferIpv4. Zmiana działa po restarcie (MS: „You must restart your computer for these changes to take effect”), więc `requiresReboot=true`.
- Ta sama wartość rejestru jest zapisywana przez `net.ipv6-disable` (0xFF). Pozycje są oznaczone w katalogu jako wzajemnie konfliktowe (pole `conflicts`, wymuszane przez silnik przy Apply).

## Źródła
- https://learn.microsoft.com/en-us/troubleshoot/windows-server/networking/configure-ipv6-in-windows – MS, dostęp 2026-10-18: `DisabledComponents` REG_DWORD, min 0x00 (domyślna), max 0xFF; „Prefer IPv4 over IPv6” = 32 / 0x20 / `xx1x xxxx`, „Recommended instead of disabling IPv6”; wymagany restart; „Values other than 0 or 32 causes the Routing and Remote Access service to fail” (0x20 jest dozwoloną wartością).
- Odczyt VM 26H2 Home i Pro, 2026-10-18.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (build 26300.9457), 2026-10-18 (Home = Pro):
- Klucz `Tcpip6\Parameters` istnieje (podklucze `Interfaces`, `Winsock`), a **`DisabledComponents` nie istnieje** (brak, nie DWORD 0). Stąd `original` = `<RemoveEntry>`.
- `Get-NetPrefixPolicy` działa bez sieci (9 wpisów): `::ffff:0:0/96` ma precedencję **35**, `::/0` ma **40**, więc domyślnie IPv6 wygrywa z IPv4.

## Detekcja i undo
- Detekcja: tylko rejestr, przez równość: dokładnie DWORD 0x20 -> `Applied`, każda inna wartość lub brak -> `NotApplied`. Silnik nie ma masek bitowych, więc np. 0x21 (ustawiony też bit Tunnel) jest `NotApplied`; apply nadpisze całą wartość, a snapshot z journala zachowa poprzednią (undo ją odtworzy). Realny skutek (kolejność adresów) nie jest wykrywany przez katalog.
- Undo: przywraca wartość ze snapshotu z journala; jeśli wartości nie było, usuwa ją (nie zapisuje 0). Bez wpisu w historii zmian fallback `original` = `<RemoveEntry>` (stan świeżego 26H2 zmierzony na VM).
- Dodatkowy test na VM: po restarcie `Get-NetPrefixPolicy` ma pokazać precedencję `::ffff:0:0/96` większą niż `::/0`. Kryterium pochodzi ze strony MS „Configure IPv6 for advanced users” („The '::ffff:0:0/96' prefix should have a higher precedence than the '::/0' prefix”), a nie z niezależnego pomiaru ruchu. Wynik jest w sekcji „Test VM”.
- Konflikt z `net.ipv6-disable` (ta sama wartość rejestru): dopóki tamta pozycja ma aktywny wpis w historii zmian, Apply tej jest odrzucany (`Refused`, bez żadnego zapisu); trzeba ją najpierw cofnąć, po czym Apply się powiedzie (testy silnika na atrapach). Tak samo odrzucane jest cofnięcie tej pozycji bez własnego wpisu w historii zmian, żeby nie nadpisać wartości tamtej. Gdy historii zmian nie da się odczytać, Apply kończy się `Failed` bez zapisu. Ograniczenie: wartość `DisabledComponents` ustawiona ręcznie poza narzędziem nie jest wykrywana jako konflikt (apply ją nadpisze, a undo przywróci ze snapshotu).

## Ryzyka i ostrzeżenia
- `risk=caution`.
- Ostrzeżenie w katalogu: „Wymaga restartu komputera.”
- Zapisywana jest cała wartość: inne bity niż 0x20 są nadpisywane, a rozpoznawane jest tylko dokładnie 0x20.
- Konflikt z `net.ipv6-disable`: opis w „Detekcja i undo”.
- Wpływ na ruch i aplikacje niezmierzony (VM bez sieci).
- Bez obietnic wydajności ani szybszego DNS.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-18, tak samo na Home i Pro: przed zmianą `NotApplied` (wartości brak), po zastosowaniu `Applied` (DWORD 32 = 0x20), po prawdziwym restarcie nadal `Applied`, po cofnięciu i drugim restarcie `NotApplied`. Stan końcowy był taki jak przed zmianą: wartości nie ma, klucz `Tcpip6\Parameters` został.
- Kolejność adresów według `Get-NetPrefixPolicy`: przed zmianą precedencja `::ffff:0:0/96` to 35, a `::/0` 40; po zastosowaniu i restarcie pierwsza jest większa niż druga, a po cofnięciu i drugim restarcie znów mniejsza. Konkretnych wartości po zastosowaniu raport nie zapisuje. To potwierdza zachowanie `Get-NetPrefixPolicy`, a nie skutek w ruchu.
- **Nie sprawdzono:** faktycznej preferencji IPv4 w ruchu (VM bez sieci), zachowania na sprzęcie z działającym IPv6.
