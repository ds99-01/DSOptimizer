# tools.netfx35 – Włącz .NET Framework 3.5

## Werdykt 26H2
Portować jako `kind=action`, `risk=safe` (kategoria „Narzędzia”, długa akcja z oknem postępu). Na świeżym 26H2 składnik `NetFx3` jest wyłączony, a jego plików nie ma na dysku. Po włączeniu przez DISM program dla .NET 3.5 kompiluje się i działa (zmierzone na Home).

## Co zmienia
Handler C# `netfx35` (`NetFx35Handler`), bez skryptu:
1. Strażnik `ServicingGuard`: działający proces `dism`, `sfc` albo `cleanmgr` = `Refused` „Poprzednia operacja serwisowania jeszcze trwa – spróbuj za chwilę.”, nic nie startuje.
2. Krok 1 z 2 „Sprawdzanie składnika”: `%SystemRoot%\System32\dism.exe /Online /English /Get-FeatureInfo /FeatureName:NetFx3`, limit 5 min. Stan pochodzi z linii `State : …`, a `/English` ustala jej treść niezależnie od języka Windows.
3. Krok 2 z 2 „Pobieranie i włączanie”: `%SystemRoot%\System32\dism.exe /Online /English /Enable-Feature /FeatureName:NetFx3 /All /NoRestart`, limit = `timeoutSeconds` = 2700 s. Pliki pobiera Windows z Windows Update. Procent z paska DISM idzie do okna postępu.
4. Po kodzie 0 albo 3010 ponowny odczyt stanu tym samym poleceniem co w kroku 1, a przy stanie `Enabled` bez restartu także odczyt `HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP\v3.5`, `Install` (DWord 1).

DISM działa przez `IServicingToolRunner`: poza Job Objectem, bez zabijania, bez „Zatrzymaj”.

Wynik po odczycie stanu przed włączeniem:

| Stan | Wynik |
|---|---|
| `Enabled` i `Install` = 1 w rejestrze | `Executed`, „.NET Framework 3.5 jest już włączony – nic nie zmieniono.” |
| `Enabled`, ale bez `Install` = 1 w rejestrze | `NotConfirmed`, ten sam komunikat co po włączaniu |
| `Enable Pending` | `Executed` z restartem, bez włączania |
| `Disable Pending` | `Failed`, najpierw trzeba uruchomić komputer ponownie |
| `Disabled`, `Disabled with Payload Removed` | włączanie |
| DISM nie zna składnika (`0x800F080C`) | `NotSupported` |
| inny kod, brak linii `State` albo nieznany stan | `Failed` z kodem i ścieżką logu, bez włączania |
| limit czasu | `NotConfirmed`, bez włączania |

Wynik włączania:

| Przebieg | Wynik |
|---|---|
| kod 0, ponowny odczyt `Enabled` i `Install` = 1 | `Executed`, „Włączono .NET Framework 3.5.” |
| kod 3010 i ponowny odczyt `Enabled`, albo ponowny odczyt `Enable Pending` | `Executed` z restartem |
| kod 0 albo 3010, a składnik dalej wyłączony | `Failed` |
| kod 0 albo 3010, a stanu nie da się odczytać | `NotConfirmed` |
| `Enabled`, ale bez `Install` = 1 w rejestrze | `NotConfirmed` |
| `0x80240438`, `0x8024402C`, `0x800F081F`, `0x800F0906` | `Failed`, „Nie wykonano – Windows nie pobrał składnika. Sprawdź połączenie z internetem i spróbuj ponownie.” |
| `0x800F0907` | `Failed`, „Nie wykonano – zasady tego komputera nie pozwalają pobrać składnika z Windows Update. Zapytaj administratora.” |
| `0x800F0954` | `Failed`, komunikat o serwerze aktualizacji firmy |
| inny kod | `Failed` z kodem szesnastkowo i ścieżką `%SystemRoot%\Logs\DISM\dism.log` |
| limit czasu | `NotConfirmed`; DISM pracuje dalej, nic więcej nie startuje |

Zasad Windows Update program tu nie zmienia, także gdy pobieranie blokuje serwer firmy.

## Źródła
- Test na VM 26H2 Home (build 26300.9457, en-US), 2026-12-27/28: stan, kody wyjścia, czas, rejestr i program testowy; próbki wyjścia DISM w `tests/DSOptimizer.Tests.Unit/Repair/Samples/netfx35-*.txt`.
- .NET Framework 3.5 w Windows 11: https://learn.microsoft.com/en-us/dotnet/framework/install/dotnet-35-windows-11 i https://learn.microsoft.com/en-us/dotnet/framework/install/dotnet-35-windows-11-faq (dostęp 2026-12-27, MS Learn). Windows 11 26H2 (kompilacja 26300) ma ten składnik; zmierzone na Home. Nie ma go dopiero Windows od kompilacji 28000 (26H1), tam jest tylko osobny instalator.
- Okno „Funkcje systemu Windows” i nazwa składnika: https://learn.microsoft.com/en-us/dotnet/framework/install/dotnet-35-windows (dostęp 2026-12-28, MS Learn).
- Kody `0x800F0906`, `0x800F081F`, `0x800F0907`: https://learn.microsoft.com/en-us/troubleshoot/windows-client/application-management/dotnet-framework-35-installation-error (KB 2734782, dostęp 2026-12-28, MS Learn). `0x800F0907` oznacza tam zasadę, która zabrania pobierania z Windows Update.
- Kod `0x8024402C` (`WU_E_PT_WINHTTP_NAME_NOT_RESOLVED`: nie można rozwiązać nazwy serwera docelowego albo proxy): https://learn.microsoft.com/en-us/windows/deployment/update/windows-update-error-reference (dostęp 2026-12-30, MS Learn).
- Kod `0x800F080C` („A Windows feature name was not recognized”, przykład dla SNMP): https://learn.microsoft.com/en-us/troubleshoot/windows-client/networking/cannot-install-snmp-wmisnmpprovider (dostęp 2026-12-28, MS Learn).
- Składniki na żądanie i WSUS: https://learn.microsoft.com/en-us/windows/deployment/update/fod-and-lang-packs (dostęp 2026-12-27, MS Learn). Od 22H2 składniki są dostępne z WSUS, a od 24H2 zasada nie ma już opcji pobierania ich wprost z Windows Update. Kodu `0x800F0954` ta strona nie wymienia.

## Wartości domyślne na świeżym 26H2
Home, 2026-12-27: `NetFx3` = `Disabled with Payload Removed`; pod `HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP` tylko `CDF`, `v4` i `v4.0`, klucz `NDP\v3.5` brak. Pro: niezmierzone.

## Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia. Skutek potwierdza ponowny odczyt stanu składnika i wartości `Install`; bez tego wynik to `NotConfirmed`, nigdy „wykonano”. Składnik wyłącza się ręcznie w oknie „Funkcje systemu Windows”.

## Ryzyka i ostrzeżenia
- `risk=safe`: włącza składnik Windows, którego pliki pobiera sam Windows; innych ustawień nie zmienia.
- Ostrzeżenia w katalogu: „Wymaga internetu: Windows pobiera składnik z Windows Update. Trwa zwykle kilka minut, czasem kilkanaście.” i „Bez cofania w programie – składnik wyłączysz w oknie „Funkcje systemu Windows”.”
- Po limicie czasu DISM pracuje dalej w tle, a kolejna długa naprawa dostaje `Refused`.
- Niezmierzone: kod 3010 i stany `Enable Pending` / `Disable Pending`, `0x800F0954` na komputerze z WSUS, `0x800F080C` na Windows bez tego składnika oraz `0x800F081F`, `0x800F0906` i `0x800F0907`.

## Test VM
Przypadek `tools-netfx35-offline` w `tests/vm/cases.psd1`: `Flow='Execute'`, VM bez sieci, oczekiwane `Failed`, kod 1 i komunikat o internecie; `Check`: składnik dalej wyłączony, bez klucza `NDP\v3.5`, `dism.exe` nie działa. Cała akcja z siecią przez program (wersja próbna 4.0.9, 2026-12-28, build 26300.10251) przeszła na Pro (en-US) i Home (pl-PL).

## Obserwacja skutku
Metoda: te same polecenia DISM uruchomione z konta administratora na czystej VM, potem kompilacja i uruchomienie małego programu dla .NET 3.5.
- **Home** (`DSO-EN-Home`, 26300.9457), 2026-12-27/28: włączanie kod 0 po 517 s i 372 s (dwa przebiegi od czystej VM), stan `Enabled`, `Install` = 1, `Version` = `3.5.30729.4926`, bez wymaganego restartu. Przed włączeniem nie było kompilatora `%SystemRoot%\Microsoft.NET\Framework64\v3.5\csc.exe` ani `v2.0.50727\mscorwks.dll`. Po włączeniu kompilator zbudował program testowy (kod 0), a program wypisał `CLR=2.0.50727.9179` (kod 0).
- Home bez sieci: `0x80240438` po 11 s, stan bez zmian.
- Bez sieci 2026-12-30, angielski Windows, Home i Pro (build 26300.9457) oraz Pro (build 26300.10251): `0x8024402C`. Od czego zależy, który z dwóch kodów zwróci DISM, nie ustalono.
- **Home** (`DSO-PL-Home`, 26300.10251), 2026-12-28, przez program: pierwsze uruchomienie włączyło składnik, drugie zwróciło „.NET Framework 3.5 jest już włączony – nic nie zmieniono.”
- **Pro** (`DSO-EN-Pro`, 26300.10251), 2026-12-28, przez program: to samo sprawdzenie przeszło. DISM uruchamianego wprost ani programu testowego na Pro nie mierzono.
