# repair.network-reset – Zresetuj ustawienia sieci

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: ostrożnie. Wymaga restartu. `netsh winsock reset` i `netsh int ip reset` działają na 26H2 Home i Pro, ale skutek widać dopiero po restarcie, a `netsh int ip reset` na świeżym systemie zawsze kończy się kodem 1 z jedną odmową dostępu przy chronionym kluczu. Dlatego ocena wyniku nie opiera się na „kod ≠ 0 = błąd”, tylko na zmierzonym wzorcu (niżej).

## Co zmienia
Skrypt uruchamia kolejno:
1. `Get-NetIPConfiguration` – konfiguracja IP każdego adaptera trafia do wyniku i do logu: alias, IPv4 z maską, brama, DNS, DHCP tak/nie. Błąd odczytu = `Failed` bez żadnej zmiany.
2. `netsh winsock reset` – kod ≠ 0 = `Failed` z wyjściem; następne polecenia nie startują.
3. `netsh int ip reset` – ocena wyniku wg reguły niżej.
4. `Clear-DnsClientCache`.

Błąd po udanym `netsh winsock reset` (kroki 3–4) kończy komunikat zdaniem: „Winsock został już zresetowany – uruchom ponownie komputer; konfiguracja IP sprzed resetu jest w pliku logu.” Kopia konfiguracji IP z kroku 1 jest w logu także przy porażce.

Komunikat po sukcesie: „Polecenia zakończone powodzeniem. Skutek po restarcie komputera. Konfiguracja IP sprzed resetu jest wyżej i w pliku logu.”

**Reguła oceny `netsh int ip reset`** (pomiar VM): kod 0 = sukces. Kod 1 **i** dokładnie jedna linia kończąca się na `failed.` **i** w następnej niepustej linii „Odmowa dost…” albo „Access is denied” **i** wszystkie pozostałe pozycje `Resetting …` kończą się `OK!` = sukces z adnotacją „Jedna pozycja chroniona przez system odmówiła dostępu – to zwykłe zachowanie Windows 11, reszta zresetowana.” Każdy inny przypadek (inny kod, więcej niż jedno `failed`, inny komunikat, brak odmowy) = `Failed` z wyjściem.

## Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22, z konta Administrator poza sesją użytkownika (sesja 0) i w sesji zalogowanego użytkownika.
- Odczyt ACL (Home): 6 podkluczy `HKLM\SYSTEM\CurrentControlSet\Control\Nsi` nie otwiera się do zapisu dla Administratora (m.in. `{eb004a00-9b1a-11d4-9123-0050047759bc}\26` i `\4`) – fabryczny stan świeżego systemu. Którego z nich dotyczy odmowa netsh, nie udało się potwierdzić (`netsh int ip reset <plik>` na 26H2 nie tworzy pliku logu).
- Dokumentacji MS (strony poleceń `netsh`) nie sprawdzono; dowodem jest test na VM. Wymóg restartu potwierdza komunikat samego narzędzia: „You must restart the computer in order to complete the reset.” Zachowanie na 26H2 pochodzi wyłącznie z pomiaru.

## Wartości domyślne na świeżym 26H2
- `netsh winsock reset`: kod 0, „Sucessfully reset the Winsock Catalog. You must restart the computer in order to complete the reset.”
- `netsh int ip reset`: kod 1, 34 pozycje, 33 × „Resetting …, OK!” i jedna „Resetting , failed.” z „Odmowa dostępu.” w następnej linii, na końcu „Restart the computer to complete this action.” Od 20. pozycji nazwy są puste.
- Odczyt 2026-10-22, Home i Pro, z konta Administrator i w sesji użytkownika identycznie.

## Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia. **Odczytu zwrotnego skutku przed restartem nie ma:** do restartu karta nadal ma stary adres, a reset katalogu Winsock i stosu IP działa dopiero po restarcie. Wynik mówi to wprost („Skutek po restarcie komputera”), a program pokazuje baner „Wymagany restart”. Konfiguracja IP sprzed resetu jest w logu, więc można ją odtworzyć ręcznie.

## Ryzyka i ostrzeżenia
- `risk=caution`: usuwa ręczną konfigurację IP i zmienia stos sieciowy; brak cofnięcia.
- Ostrzeżenia w katalogu (pokazywane też w oknie potwierdzenia): „Ręcznie ustawiony adres IP, maska i brama znikną. Karta sieciowa pobierze adres automatycznie (DHCP).” oraz „VPN i programy sieciowe mogą wymagać ustawienia od nowa.” O restarcie mówi pole `requiresReboot`, a brak cofania wynika z `kind=action`.
- Uwagi w katalogu: „Obecne ustawienia IP DSOptimizer zapisuje w logu, więc możesz je potem wpisać ręcznie.” oraz „Ręcznie ustawione serwery DNS zostają.”
- Pomiar wykonano przy rozłączonej karcie (netsh zapisał `DisableDhcpOnConnect=1` przy `EnableDHCP=1`); przypadku „karta podłączona, `EnableDHCP=0`” nie zmierzono.
- Pozycja celowo nie używa: `netcfg -d`, `ipconfig /release|/renew`, `netsh winhttp reset proxy`.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-22 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-22, Home i Pro, bez sieci: wynik `Executed` z kodem 0 i wymaganym restartem. Komunikat zawierał konfigurację IP sprzed resetu, kod 0 z `netsh winsock reset` i kod 1 z `netsh int ip reset` z adnotacją. Po resecie `netsh winsock show catalog` działało.
- **Nie sprawdzono (do potwierdzenia na sprzęcie):** stanu po restarcie komputera, gdy reset wykonała ta pozycja, oraz działania na podłączonej karcie z ręcznym adresem IP. Restart po samych poleceniach `netsh` zmierzono osobno (niżej).

## Obserwacja skutku
Metoda: kody wyjścia i pełne wyjście `netsh`, odczyt rejestru `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{GUID}` (`IPAddress`, `SubnetMask`, `DefaultGateway`, `NameServer`) przed resetem, zaraz po nim i po restarcie VM; adres IP i serwery DNS ustawiono wcześniej ręcznie.
- **Home** (build 26300.9457, bez sieci), 2026-10-22: `winsock reset` kod 0; `int ip reset` kod 1 (jedna odmowa dostępu, reszta OK). Wartości `IPAddress`, `SubnetMask`, `DefaultGateway` znikają z rejestru od razu; ręczny adres działa do restartu, po restarcie karta jest na DHCP (APIPA, bo bez sieci). Ręczne serwery DNS (`NameServer`) przetrwały reset i restart.
- **Pro** (build 26300.9457), 2026-10-22: identyczny wynik jak Home, w powtórce bez sieci. Wyniki sieciowe pierwszego przebiegu są nieważne (po resecie karta nie dostała adresu z DHCP), więc wynik opiera się na powtórce.
