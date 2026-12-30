# privacy.edge-newtab-content – Ukryj treści MSN i domyślne kafelki na nowej karcie Edge

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Nie należy do sugerowanych. Dwie polityki Edge, każda z osobno obserwowanym skutkiem; test na VM 26H2 (Home i Pro) pokazał, że z nowej karty znika kanał MSN (`NewTabPageContentEnabled`), a z domyślnych kafelków zostaje tylko Microsoft 365 (`NewTabPageHideDefaultTopSites`). Niesugerowana, bo Edge traktuje te ustawienia jako polityki zarządzane przez organizację.

## Co zmienia
- `HKLM\SOFTWARE\Policies\Microsoft\Edge`, dwie wartości **DWord**: `NewTabPageContentEnabled` ustawiana na `0` i `NewTabPageHideDefaultTopSites` ustawiana na `1`; `scope=machine`.
- Na świeżym 26H2 nie ma klucza `Edge` (klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje). Apply tworzy klucz; co dzieje się z nim przy cofnięciu, opisuje „Detekcja i undo”.
- Bez restartu Windows. Edge w teście był uruchamiany od nowa w każdej fazie; czy otwarte już okno Edge pokazuje zmianę od razu, nie sprawdzono.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-11-07 (build 26300.9457, nieaktywowany Windows, konto lokalne, z siecią): zapis przez API rejestru (.NET) i obserwacja strony `edge://newtab` (UI Automation, zrzuty) oraz odczyt tabeli `edge://policy`.
- Strony polityk Microsoft Edge (MS Learn, dostęp 2026-11-07; obie: ścieżka `SOFTWARE\Policies\Microsoft\Edge`, `REG_DWORD`, bez oznaczenia jako przestarzałe, bez ograniczenia do komputerów w domenie albo w MDM):
  - indeks polityk: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies (ms.date 2026-11-04);
  - `NewTabPageContentEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/newtabpagecontentenabled (ms.date 2026-05-20): „If you disable this policy, Microsoft Edge doesn't display Microsoft content on the new tab page.”; polityka obejmuje „all profile types, namely unsigned local user profiles, profiles signed in using a Microsoft Account”; dostęp 2026-12-30: „Applies to a profile that is signed in with a Microsoft account: No”;
  - `NewTabPageHideDefaultTopSites`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/newtabpagehidedefaulttopsites (ms.date 2026-05-20): „If you set this policy to true, the default top site tiles are hidden.”; dostęp 2026-12-30: „Applies to a profile that is signed in with a Microsoft account: No”.
- Win11Debloat: https://github.com/Raphire/Win11Debloat (gałąź master), pliki `Config/Features.json` linie 540–544 i `Regfiles/Disable_Edge_Ads_And_Suggestions.reg` linie 2–16; dostęp 2026-11-06.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (angielski Windows), 2026-11-07: klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje, klucza `HKLM\SOFTWARE\Policies\Microsoft\Edge` i obu wartości **brak** (na nowej karcie kanał MSN i sześć domyślnych kafelków).

## Detekcja i undo
- Detekcja: wszystkie wartości z sekcji „Co zmienia” równe zapisanym -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie) i usuwa klucz `Edge`, jeśli utworzyło go apply i jest pusty; gdy są w nim wartości innej pozycji Edge, klucz zostaje, a program zgłasza to ostrzeżeniem. `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `HKLM\SOFTWARE\Policies\Microsoft` istniał przed apply i zostaje.
- Klucz `Edge` jest wspólny z innymi pozycjami Edge (np. `privacy.edge-shopping-recommendations`); gdy przed apply istniał z wartościami innej pozycji, undo zostawia klucz i te wartości. Sprawdza to osobny test na VM.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`: znika treść MSN i domyślne kafelki; utraty funkcji nie zaobserwowano.
- Bez ostrzeżeń w katalogu. Uwaga w katalogu: „W Edge zalogowanym kontem Microsoft zmiana może nie zadziałać; tego nie sprawdzono.” Napis o organizacji w programie (`organizationNotice` = `edge`): „Edge traktuje te ustawienia jako narzucone przez organizację i nie pozwala ich zmienić.”
- Podstawą tego napisu jest tabela `edge://policy`: obie polityki jako Platform, Device, Mandatory, status OK. Informacji o zarządzaniu przez organizację przy ustawieniach nowej karty nie odczytano (brzmienia ustawień nowej karty nie odczytano ani po angielsku, ani po polsku); przy innych politykach Edge taka informacja pojawia się obok zablokowanego ustawienia (`privacy.edge-shopping-recommendations`).
- Z kafelków zostaje Microsoft 365. Kafelków dodanych przez użytkownika nie sprawdzano.

## Test VM
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** na Home (angielski Windows) i Pro (angielski i polski Windows). Test wykrył stan przed zmianą (`NotApplied`), zastosował pozycję (`Applied`), cofnął ją i znowu wykrył `NotApplied`. To test zapisu i cofnięcia; skutek opisuje „Obserwacja skutku”.
- Osobny test sprawdził, że cofnięcie tej pozycji zostawia klucz `Edge` i zapisaną wcześniej wartość `EdgeShoppingAssistantEnabled`: **Passed** na tych samych wersjach.

## Obserwacja skutku
Edge uruchamiany od nowa w każdej fazie z flagą `--no-first-run` (bez niej ekran powitalny zasłaniał stronę). Odczyt strony `edge://newtab` i tabeli `edge://policy` (UI Automation, zrzuty) przed zapisem, po zapisie i po cofnięciu. Treść MSN i nazwy kafelków były po polsku na obu VM (lokalizacja po adresie IP).
- **Home** (angielski Windows), 2026-11-07.
  - `NewTabPageContentEnabled` (Edge 152.0.4191.66 przed i po zapisie, 157.0.4341.42 po cofnięciu). Przed zapisem kanał MSN (artykuły, reklamy produktów); po zapisie kanału nie ma (elementy UI Automation 219 → 72); po cofnięciu kanał wraca. W `edge://policy`: `false`, Platform, Device, Mandatory, status OK.
  - `NewTabPageHideDefaultTopSites` (Edge 157.0.4341.42). Przed zapisem kafelki Microsoft 365, Booking.com, Allegro, Rtv Euro Agd, Mediamarkt, LinkedIn; po zapisie tylko Microsoft 365. W `edge://policy`: `true`, Platform, Device, Mandatory, status OK. Fazy po cofnięciu na Home nie odczytano, bo inne okna zasłoniły Edge.
- **Pro** (angielski Windows), 2026-11-07.
  - `NewTabPageContentEnabled` (Edge 152.0.4191.66 przed zapisem, 157.0.4341.42 po zapisie i po cofnięciu). Ten sam wynik co na Home (elementy UI Automation 218 → 71), także w `edge://policy`.
  - `NewTabPageHideDefaultTopSites`, dwie próby. W pierwszej przed zapisem sześć kafelków, po zapisie jeden; `edge://policy` zasłoniło inne okno. W drugiej (Edge 152.0.4191.66) po zapisie tylko Microsoft 365, po cofnięciu te same sześć kafelków co na Home; w `edge://policy` jak na Home.
- Nie sprawdzono: profilu Edge zalogowanego kontem Microsoft. Strona `NewTabPageContentEnabled` podaje o nim dwie sprzeczne rzeczy: opis obejmuje profile z kontem Microsoft, a wiersz „Applies to…” mówi „No”.
- Nie sprawdzono: brzmienia ustawień nowej karty w Edge i tego, czy przy nich pojawia się informacja o zarządzaniu przez organizację.
