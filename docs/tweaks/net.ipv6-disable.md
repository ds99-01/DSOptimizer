# net.ipv6-disable – Wyłącz IPv6

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: eksperymentalne, z ostrzeżeniami opartymi na dokumentacji MS. Wartość 0xFF jest udokumentowana („IPv6 disabled”), ale MS wprost nie zaleca wyłączania IPv6 i poleca Prefer IPv4 (`net.ipv6-prefer-ipv4`). Opis z poprzedniej wersji („odciąża DNS”, „przyspiesza rozwiązywanie nazw”) i ostrzeżenia o Intune/DirectAccess nie mają źródła MS, więc nie wchodzą do katalogu.

## Co zmienia
- `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters`, wartość `DisabledComponents`, **DWord**: brak -> `0xFF` (255). `scope=machine`, zapis przez API rejestru w C#, bez skryptu.
- Wartość `0xFFFFFFFF` nie jest używana: MS pisze, że opóźnia start systemu o pięć sekund, a poprawna wartość to 0xFF.
- Zmiana działa po restarcie (MS), więc `requiresReboot=true`.
- Ta sama wartość rejestru jest zapisywana przez `net.ipv6-prefer-ipv4` (0x20); pozycje są oznaczone jako wzajemnie konfliktowe (pole `conflicts`, wymuszane przez silnik przy Apply).

## Źródła
- https://learn.microsoft.com/en-us/troubleshoot/windows-server/networking/configure-ipv6-in-windows – MS, dostęp 2026-10-18: 255 / 0xFF / `1111 1111` = IPv6 disabled (max); „We don't recommend that you disable IPv6 or IPv6 components or unbind IPv6 from interfaces. If you do, some Windows components might not function”; „You cannot completely disable IPv6… you will still be able to run ping `::1`”; pole wyboru IPv6 karty nie zmienia stanu (oczekiwane zachowanie); 0xffffffff -> opóźnienie startu o pięć sekund; „Values other than 0 or 32 causes the Routing and Remote Access service to fail”; wymagany restart.
- Odczyt VM 26H2 Home i Pro, 2026-10-18.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (build 26300.9457), 2026-10-18 (Home = Pro):
- Klucz `Tcpip6\Parameters` istnieje, a **`DisabledComponents` nie istnieje** (brak, nie DWORD 0). Stąd `original` = `<RemoveEntry>`.
- `Get-NetAdapterBinding -ComponentID ms_tcpip6`: 1 wiązanie (Ethernet), `Enabled` = true. Opis wiązania jest po polsku, więc nie służy do detekcji.

## Detekcja i undo
- Detekcja: tylko rejestr, przez równość: dokładnie DWORD 0xFF -> `Applied`; 0xFFFFFFFF, 0x20 i każda inna wartość lub brak -> `NotApplied`. Nie ma sprawdzenia realnego stanu stosu (MS nie podaje do tego udokumentowanego odczytu; pole wyboru karty się nie zmienia), więc `Applied` znaczy „wartość ustawiona wg MS”.
- Undo: przywraca wartość ze snapshotu z journala; jeśli wartości nie było, usuwa ją (nie zapisuje 0). Bez wpisu w historii zmian fallback `original` = `<RemoveEntry>`; jeśli przed zmianą działało `net.ipv6-prefer-ipv4` bez wpisu w historii zmian, to ustawienie zostanie utracone.
- Konflikt z `net.ipv6-prefer-ipv4` (ta sama wartość rejestru): dopóki tamta pozycja ma aktywny wpis w historii zmian, Apply tej jest odrzucany (`Refused`, bez żadnego zapisu); trzeba ją najpierw cofnąć, po czym Apply się powiedzie (testy silnika na atrapach). Tak samo odrzucane jest cofnięcie tej pozycji bez własnego wpisu w historii zmian, żeby nie nadpisać wartości tamtej. Gdy historii zmian nie da się odczytać, Apply kończy się `Failed` bez zapisu. Ograniczenie: wartość `DisabledComponents` ustawiona ręcznie poza narzędziem nie jest wykrywana jako konflikt (apply ją nadpisze, a undo przywróci ze snapshotu).

## Ryzyka i ostrzeżenia
- `risk=experimental`.
- Ostrzeżenia w katalogu: „Microsoft nie zaleca wyłączania IPv6: część funkcji Windows może przestać działać, np. usługa Routing and Remote Access.” oraz „Wymaga restartu komputera.”
- MS zaleca Prefer IPv4 zamiast wyłączania. Usługa Routing and Remote Access przestaje działać przy wartościach innych niż 0 i 32; `::1` nadal odpowiada, a pole wyboru IPv6 karty się nie zmienia.
- Konflikt z `net.ipv6-prefer-ipv4`: opis w „Detekcja i undo”.
- Bez obietnic wydajności.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-18, tak samo na Home i Pro: przed zmianą `NotApplied` (wartości brak), po zastosowaniu `Applied` (DWORD 255 = 0xFF), po prawdziwym restarcie nadal `Applied`, po cofnięciu i drugim restarcie `NotApplied`. Stan końcowy był taki jak przed zmianą: wartości nie ma, klucz `Tcpip6\Parameters` został.
- Test sprawdza tylko wartość rejestru i jej trwałość po restarcie. MS nie definiuje odczytu stanu stosu przy 0xFF ani tego, jak wygląda wtedy `Get-NetPrefixPolicy`, a pole wyboru karty się nie zmienia.
- **Nie sprawdzono:** skutku dla składników Windows i ruchu (VM bez sieci), czasu startu, zachowania usług zależnych od IPv6.
