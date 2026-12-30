# net.network-private – Zmień aktywną sieć z publicznej na prywatną

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: ostrożnie, w ograniczonym zakresie. Zmieniane są wyłącznie **aktywne profile `Public`** (nigdy `DomainAuthenticated`, `Private` ani profile bez łączności; poprzednia wersja zmieniała **wszystkie** profile). Gdy takiego profilu nie ma, akcja kończy się błędem z komunikatem („Failed”), a nie zielonym `Executed` bez efektu.

Akcja nie ma detekcji, journala ani undo. Jedyny dowód skutku to **odczyt zwrotny** kategorii po zmianie (kod wyjścia 0 tylko wtedy, gdy każdy zmieniony profil jest teraz `Private`).

## Co zmienia
- Skrypt (PowerShell 5.1) czyta `Get-NetConnectionProfile`, wybiera profile z `NetworkCategory` = `Public` oraz `IPv4Connectivity` lub `IPv6Connectivity` ≠ `Disconnected`, i dla każdego woła `Set-NetConnectionProfile -InputObject <profil> -NetworkCategory Private`. Potem czyta profile ponownie i sprawdza kategorię każdego zmienionego (dopasowanie po `InterfaceIndex` i `Name`).
- Porównania idą po **nazwie enuma** (`[string]$p.NetworkCategory -eq 'Public'`), nie po liczbie ani po sformatowanym tekście zależnym od języka. Nazwy enumów nie są tłumaczone; profil z surową liczbą zamiast nazwy nie zostałby uznany za `Public` (skrypt odmawia zamiast zgadywać numerację, której MS nie opublikowało dla klasy `MSFT_NetConnectionProfile`).
- Wynik akcji podaje dla każdego zmienionego profilu nazwę, alias interfejsu, indeks i poprzednią kategorię oraz gotową wskazówkę ręcznego cofnięcia (`-InterfaceIndex <n> -NetworkCategory Public`).
- Brak aktywnego profilu `Public` (także pusty wynik `Get-NetConnectionProfile`): błąd z komunikatem „brak aktywnego połączenia w profilu publicznym – nic nie zmieniono”, kod wyjścia 1, nic nie zmienione.
- Nie dotyka: `DomainAuthenticated` (MS: „You cannot set the DomainAuthenticated type by using this cmdlet”), profili `Private`, profili bez łączności, zapory, usług, rejestru.

## Źródła
- https://learn.microsoft.com/en-us/powershell/module/netconnection/set-netconnectionprofile – MS Learn, dostęp 2026-10-18: `-NetworkCategory` (`Public`, `Private`, `DomainAuthenticated`), `-InputObject`, filtry; „Private”: „Your PC is discoverable and can be used for printer and file sharing if you set it up”, „Public”: „Your PC is hidden from other devices on the network and can't be used for printer and file sharing”; „You cannot set the DomainAuthenticated type by using this cmdlet”.
- https://learn.microsoft.com/en-us/powershell/module/netconnection/get-netconnectionprofile?view=windowsserver2025-ps – MS Learn, dostęp 2026-10-18: odczyt profili, `NetworkCategory`, `IPv4Connectivity`, `IPv6Connectivity`, `InterfaceIndex`.
- https://learn.microsoft.com/en-us/windows/security/operating-system-security/network-security/windows-firewall/ – MS Learn (updated_at 2026-10-08), dostęp 2026-10-18: profile zapory (domain/private/public), reguły per profil, Private można ustawić ręcznie, Public to domyślny profil sieci niezidentyfikowanych; `Get-NetConnectionProfile`/`Set-NetConnectionProfile` do zmiany kategorii. Sformułowanie „networks at home or work, where you know and trust the people and devices on the network” dla Private.
- Wskazówka (tylko ze streszczenia wyszukiwarki, nie z pełnej strony): wątki MS Q&A o błędzie „not found” przy filtrach `Set-NetConnectionProfile` oraz o „Provider load failure” przy odczycie `MSFT_NetConnectionProfile` przez .NET WMI; stąd odczyt cmdletem w PowerShell, nie klasą CIM z C#.
- Strony referencyjnej klasy `MSFT_NetConnectionProfile` (przestrzeń `root\StandardCimv2`, wartości liczbowe `NetworkCategory`) MS Learn nie ma; dlatego skrypt nie zależy od liczb.
- Odczyt VM 26H2 Home i Pro, 2026-10-18.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (build 26300.9457, 2026-10-18; obie tak samo): `Get-NetConnectionProfile` zwraca **0 obiektów, bez błędu**; `Get-NetAdapter` pokazuje jedną kartę Ethernet (Microsoft Hyper-V Network Adapter) w stanie `Disconnected`; klasa CIM `MSFT_NetConnectionProfile` w `root\StandardCimv2` jest dostępna i pusta. Wartość `NetworkCategory` (nazwa enuma albo liczba) i `IPv4Connectivity` **nie były obserwowane** (brak obiektów do odczytu).

## Detekcja i undo
Brak detekcji (`kind=action`). **Brak cofnięcia** (brak journala): akcja wypisuje poprzednią kategorię i indeks interfejsu każdego zmienionego profilu, a ręcznie kategorię przywrócisz oficjalnym cmdletem: `Set-NetConnectionProfile -InterfaceIndex <indeks> -NetworkCategory Public`. Gdy zmiana jednego z kilku profili się nie powiedzie albo odczyt zwrotny jej nie potwierdzi, komunikat błędu wymienia także profile już zmienione (z poprzednią kategorią), żeby było je czym cofnąć.

## Ryzyka i ostrzeżenia
- `risk=caution`. Dosłownie z MS: Private = „networks at home or work, where you know and trust the people and devices on the network”; w Private „Your PC is discoverable and can be used for printer and file sharing if you set it up”. Na obcej sieci (kawiarnia, hotel, cudze biuro) to obniżenie ochrony. Zapora Windows przełącza się na reguły profilu Private; MS nie wymienia na stronie przeglądowej, które reguły są wtedy włączone, więc narzędzie nie obiecuje konkretnych skutków.
- Ostrzeżenie w katalogu: „Tylko w zaufanej sieci domowej lub firmowej. W kawiarni, hotelu i obcej sieci osłabia ochronę komputera.”
- Polityka „Network List Manager Policies” (wskazówka z MS Q&A) może blokować zmianę kategorii; zachowanie `Set-NetConnectionProfile` pod nią niesprawdzone.
- Potwierdzenie w UI przed uruchomieniem.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji, ale tylko dla ścieżki bez sieci.
- Szczegóły z 2026-10-18, Home i Pro: VM nie ma żadnego profilu sieci, więc akcja zakończyła się kodem 1 i wynikiem `Failed` z komunikatem „brak aktywnego połączenia w profilu publicznym – nic nie zmieniono”. Niczego nie zmieniła. To jedyna ścieżka sprawdzalna na tych VM.
- Prawdziwa zmiana profilu `Public` → `Private`: **Skipped** na każdej wersji (brak sieci na VM).

**Nietestowane na VM: brak sieci.** Nie sprawdzono: zmiany prawdziwego profilu, odczytu `NetworkCategory` i `IPv4Connectivity` jako nazw enumów na prawdziwym profilu (założenie: PowerShell podaje angielską nazwę; gdyby było inaczej, skrypt zakończy się komunikatem „brak aktywnego połączenia…” zamiast zmieniać cokolwiek), zachowania zapory po zmianie ani zachowania pod polityką. Skutek sieciowy (widoczność komputera, reguły zapory) jest poza zakresem testów VM.
