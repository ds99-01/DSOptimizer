# privacy.diagtrack – Wyłącz usługę telemetrii DiagTrack

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie. Należy do sugerowanych. Test na VM 26H2 (Home i Pro) pokazał, że usługa zostaje zatrzymana i nie startuje po restarcie, a wyszukiwanie Windows Update po restarcie z wyłączoną usługą działa. Brak dokumentacji MS dla wyłączania tej usługi, dowód: test na VM. Pozycja nie obiecuje, że Windows przestanie wysyłać dane diagnostyczne.

## Co zmienia
- Usługa `DiagTrack` (`services[]`): `startType=Disabled`, `stop=true`; `scope=machine`. Bez wpisów rejestru i bez skryptu (API usług w C#).
- Detekcja opiera się na **typie startu**, nie na tym, czy usługa działa. Undo przywraca typ startu ze snapshotu także wtedy, gdy usługa była w chwili capture w stanie `StartPending` (test jednostkowy, bez prawdziwego polecenia).
- Pozycja nie zmienia polityki `AllowTelemetry` (osobna pozycja `privacy.diagnostic-data-required`).

## Źródła
- Strona MS o danych diagnostycznych nazywa komponent „Connected User Experiences and Telemetry”, a jako metody zarządzania podaje wyłącznie polityki (`System/AllowTelemetry`, `LimitDumpCollection`, `LimitDiagnosticLogCollection`) i GPO; zatrzymanie lub wyłączenie usługi `DiagTrack` nie jest tam opisane (**brak dokumentacji MS**).
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zmiana przez API usług, restart VM, wyszukiwanie przez Windows Update Agent.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (polski Windows), 2026-10-21: `DiagTrack` typ startu **Automatic**, stan **Running**; `original` w katalogu = Automatic.

## Detekcja i undo
- Detekcja: typ startu `Disabled` -> `Applied`; inny typ startu -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (typ startu i, gdy usługa działała, jej start); `original` = Automatic to tylko fallback.

## Ryzyka i ostrzeżenia
- `risk=caution`, `suggested=true`.
- Ostrzeżenie w katalogu: „Dane o błędach Windows Update mogą przestać być wysyłane. Microsoft nie opisuje wyłączania tej usługi.” Uwagi w katalogu: „Przy kłopotach z aktualizacjami cofnij zmianę.” oraz „Nie gwarantuje, że Windows przestanie wysyłać dane diagnostyczne.”
- Podstawa ostrzeżenia o Windows Update: „Configure Windows diagnostic data in your organization”, https://learn.microsoft.com/en-us/windows/privacy/configure-windows-diagnostic-data-in-your-organization (dostęp 2026-12-30): „Because no Windows Update information is collected when diagnostic data is off, important information about update failures isn't sent.” To zdanie dotyczy wyłączonych danych diagnostycznych, a nie samej usługi `DiagTrack`, dlatego program mówi tylko „mogą”.
- Na VM (Home i Pro) wyszukiwanie Windows Update po restarcie z wyłączoną usługą działało (szczegóły w „Obserwacja skutku”). To jedna obserwacja, nie gwarancja.
- Znane ograniczenie programu: usługę zatrzymuje tylko wtedy, gdy jest `Running`; usługa jeszcze startująca w chwili apply może działać do restartu. Typ startu to `Disabled` w obu przypadkach.
- Restart komputera nie jest wymagany (skutek od razu, trwały po restarcie).
- Zysku wydajności nie mierzono.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied` (usługa `Disabled` i `Stopped`), po cofnięciu `NotApplied` (typ startu automatyczny, usługa `Running`, jak przed zmianą). Stan po zastosowaniu potwierdził niezależny odczyt.

## Obserwacja skutku
- **Home** (polski Windows), 2026-10-21. Metoda: stan usługi (typ startu, uruchomienie) po zmianie i po restarcie VM; Windows Update Agent `Search("IsInstalled=0 and Type='Software'")` po restarcie. Wynik: usługa zatrzymana i nie startuje po restarcie; wyszukiwanie: ResultCode=2 (powodzenie), 4 aktualizacje, bez błędu. Po cofnięciu: Automatic i Running.
- **Pro** (polski Windows), 2026-10-21. Ta sama metoda i ten sam wynik.
