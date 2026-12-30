# repair.dns-flush – Wyczyść pamięć DNS

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: bezpieczne (kategoria „Naprawy”). Czyszczenie pamięci podręcznej rozwiązywania nazw (`Clear-DnsClientCache`) działa na 26H2 Home i Pro, a skutek da się potwierdzić odczytem zwrotnym (`Get-DnsClientCache`). Bez cofnięcia: pamięć odbudowuje się sama.

## Co zmienia
Czyści pamięć podręczną klienta DNS (usługa `Dnscache`). Nie zmienia ustawień DNS, pliku `hosts`, rejestru ani konfiguracji kart. Skrypt:
1. `Get-DnsClientCache` – odczyt przed (liczba wpisów do komunikatu).
2. `Clear-DnsClientCache`.
3. `Get-DnsClientCache` – odczyt zwrotny, porównany z plikiem `%SystemRoot%\System32\drivers\etc\hosts` (tylko odczyt).

Kryterium sukcesu: każdy wpis, który zostaje w pamięci po czyszczeniu, dotyczy nazwy z pliku `hosts` albo jej nazwy odwrotnej (`*.in-addr.arpa`, `*.ip6.arpa`), dowolnego typu i statusu. Pusta pamięć też jest sukcesem. Inny wpis = `Failed` „Pamięć DNS nie została wyczyszczona: zostało N wpisów.” Sukces: „Wyczyszczono pamięć DNS (przed: N wpisów, po: M – tylko wpisy z pliku hosts).”

Spadek liczby wpisów nie jest dowodem: `Get-DnsClientCache` nie pokazuje nazw publicznych rozwiązanych przez `Resolve-DnsName` ani przez aplikacje (pomiar na Pro z siecią), więc „przed” bywa mniejsze, niż się wydaje.

## Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22: `ipconfig /flushdns` (kod 0) i `Clear-DnsClientCache` dają ten sam stan pamięci.
- Dokumentacji MS (strony cmdletów `Clear-DnsClientCache` i `Get-DnsClientCache`) nie sprawdzono; dowodem jest test na VM. Zachowanie „zostają wpisy z `hosts`” pochodzi wyłącznie z pomiaru.

## Wartości domyślne na świeżym 26H2
Pamięć DNS po czyszczeniu na VM, na której test dopisał wpis do `hosts` (to nie jest stan samego Windows): Home 2 wpisy (A nazwy z `hosts` i PTR `67.45.123.10.in-addr.arpa`, TTL ok. 604 700 s), Pro tak samo (odczyt 2026-10-22). Z siecią (Pro): 3 wpisy, wszystkie z `hosts` (A, PTR i negatywny AAAA ze statusem 9501); `wpad` i nazwa negatywna znikają.

## Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia. Dowodem skutku jest odczyt zwrotny w skrypcie: kod 0 bez niego nie wystarcza. Pamięć odbuduje się sama przy kolejnych zapytaniach.

## Ryzyka i ostrzeżenia
- `risk=safe`: operacja nie zmienia żadnych ustawień, a pamięć odbudowuje się sama.
- Wpisy z `hosts` zostają w pamięci po czyszczeniu (normalne zachowanie Windows) i program liczy je jako wyczyszczone.
- Pierwsze otwarcie stron po czyszczeniu może być chwilę wolniejsze.
- Akcja nie naprawia sieci i nie zmienia serwerów DNS.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-22 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-22, Home i Pro, bez sieci: test dopisał do `hosts` wpis testowy, program zgłosił „Wyczyszczono pamięć DNS (przed: 2 wpisów, po: 2 – tylko wpisy z pliku hosts)”, a niezależny odczyt `Get-DnsClientCache` to potwierdził.
- **Nie sprawdzono:** czy ta pozycja usuwa z pamięci wpis spoza `hosts`. Bez sieci zwykłe odpowiedzi DNS nie trafiają do pamięci, więc test tego nie pokazuje; zostaje to do obserwacji na sprzęcie.

## Obserwacja skutku
Metoda: odczyt `Get-DnsClientCache` przed i po `Clear-DnsClientCache` (i `ipconfig /flushdns`), po rozwiązaniu nazw (`Resolve-DnsName`) przy podłączonej sieci.
- **Home** (build 26300.9457, bez sieci), 2026-10-22: po czyszczeniu (obie metody) zostają tylko 2 wpisy z `hosts` (A nazwy i PTR). Skutek: pamięć wyczyszczona poza wpisami z `hosts`.
- **Pro** (build 26300.9457), 2026-10-22: bez sieci jak Home; z siecią 3 wpisy, wszystkie z `hosts`, a `wpad` i wpis negatywny znikają. Nazwy publiczne rozwiązane przez `Resolve-DnsName` nie były widoczne w `Get-DnsClientCache` ani przed, ani po czyszczeniu, dlatego kryterium nie opiera się na spadku liczby wpisów.
