# privacy.edge-shopping-recommendations – Wyłącz zakupy i rekomendacje w Edge

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Nie należy do sugerowanych. Trzy polityki Edge zapisane razem; test na VM 26H2 (Home i Pro) pokazał skutek w ustawieniach Edge (ustawienie zakupów wyłączone i zablokowane, z informacją o zarządzaniu przez organizację). Osobny skutek widać tylko dla `EdgeShoppingAssistantEnabled`; `ShowRecommendationsEnabled` i `SpotlightExperiencesAndRecommendationsEnabled` nie miały osobnej obserwacji, ich działanie opisują strony Microsoftu. Niesugerowana, bo Edge pokazuje ustawienie jako zarządzane przez organizację.

## Co zmienia
- `HKLM\SOFTWARE\Policies\Microsoft\Edge`, trzy wartości **DWord** ustawiane na `0`: `EdgeShoppingAssistantEnabled`, `ShowRecommendationsEnabled`, `SpotlightExperiencesAndRecommendationsEnabled`; `scope=machine`.
- Na świeżym 26H2 nie ma klucza `Edge` (klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje). Apply tworzy klucz; co dzieje się z nim przy cofnięciu, opisuje „Detekcja i undo”.
- Bez restartu Windows. Edge w teście był uruchamiany od nowa w każdej fazie; strona Microsoftu polityki `SpotlightExperiencesAndRecommendationsEnabled` podaje „Requires browser restart”, więc otwarte okno Edge może nie pokazać zmiany do ponownego uruchomienia przeglądarki.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-11-07 (build 26300.9457, nieaktywowany Windows, konto lokalne, z siecią): zapis przez API rejestru (.NET) i obserwacja w Edge (UI Automation, zrzuty) oraz odczyt tabeli `edge://policy`.
- Strony polityk Microsoft Edge (MS Learn, dostęp 2026-11-07; wszystkie: ścieżka `SOFTWARE\Policies\Microsoft\Edge`, `REG_DWORD`, bez oznaczenia jako przestarzałe, bez ograniczenia do komputerów w domenie albo w MDM):
  - indeks polityk: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies (ms.date 2026-11-04);
  - `EdgeShoppingAssistantEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/edgeshoppingassistantenabled (ms.date 2026-05-20): „If you disable this policy, shopping features such as price comparison, coupons, rebates, and express checkout aren't automatically found for retail domains.”; dostęp 2026-12-30: „Applies to a profile that is signed in with a Microsoft account: No”;
  - `ShowRecommendationsEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/showrecommendationsenabled (ms.date 2026-05-20): „If you disable this setting, users won't receive any recommendations or notifications from Microsoft Edge.”; dostęp 2026-12-30: „Applies to a profile that is signed in with a Microsoft account: No”;
  - `SpotlightExperiencesAndRecommendationsEnabled`: https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/spotlightexperiencesandrecommendationsenabled (ms.date 2026-05-20): „If you disable this setting, spotlight experiences and recommendations are turned off.”, „Requires browser restart”, tylko Windows; dostęp 2026-12-30: „Applies to a profile that is signed in with a Microsoft account: Yes”.
- Win11Debloat: https://github.com/Raphire/Win11Debloat (gałąź master), pliki `Config/Features.json` linie 540–544 i `Regfiles/Disable_Edge_Ads_And_Suggestions.reg` linie 2–16; dostęp 2026-11-06.
- privacy.sexy: https://github.com/undergroundwires/privacy.sexy (gałąź master), plik `src/application/collections/windows.yaml`, linie 10145–10277; dostęp 2026-11-06.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (angielski Windows), 2026-11-07: klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje, klucza `HKLM\SOFTWARE\Policies\Microsoft\Edge` i wszystkich trzech wartości **brak** (ustawienie zakupów w Edge włączone i aktywne).

## Detekcja i undo
- Detekcja: wszystkie wartości z sekcji „Co zmienia” równe zapisanym -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie) i usuwa klucz `Edge`, jeśli utworzyło go apply i jest pusty; gdy są w nim wartości innej pozycji Edge, klucz zostaje, a program zgłasza to ostrzeżeniem. `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `HKLM\SOFTWARE\Policies\Microsoft` istniał przed apply i zostaje.
- Klucz `Edge` jest wspólny z innymi pozycjami Edge; gdy przed apply istniał z innymi wartościami, undo zostawia klucz i te wartości.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`: wyłącza funkcje zakupowe Edge; utraty innej funkcji nie zaobserwowano.
- Bez ostrzeżeń w katalogu. Uwaga w katalogu: „W Edge zalogowanym kontem Microsoft zmiana może nie zadziałać; tego nie sprawdzono.” Napis o organizacji w programie (`organizationNotice` = `edge`): „Edge traktuje te ustawienia jako narzucone przez organizację i nie pozwala ich zmienić.”
- Polityki widać w `edge://policy` jako ustawione dla urządzenia. Brzmienia tej informacji i ustawienia zakupów po polsku nie odczytano, dlatego teksty programu po polsku opisują je bez cytatu; po angielsku: „This setting is managed by your organization.” przy „Save time and money with Shopping in Microsoft Edge”.
- `ShowRecommendationsEnabled` według strony Microsoftu wyłącza wszystkie rekomendacje i powiadomienia Edge; na VM nie było monitów, banerów ani osobnego ustawienia, więc tego skutku nie obserwowano.

## Test VM
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** na Home (angielski Windows) i Pro (angielski i polski Windows). Test wykrył stan przed zmianą (`NotApplied`), zastosował pozycję (`Applied`), cofnął ją i znowu wykrył `NotApplied`. To test zapisu i cofnięcia; skutek opisuje „Obserwacja skutku”.

## Obserwacja skutku
- **Home** (angielski Windows), 2026-11-07. Metoda: Edge uruchamiany od nowa w każdej fazie z flagą `--no-first-run` (bez niej ekran powitalny zasłaniał stronę), strona `edge://settings/?search=shopping` (UI Automation, zrzuty) i tabela `edge://policy`, przed zapisem, po zapisie i po cofnięciu. Edge 152.0.4191.66 przed zapisem, 157.0.4341.42 po zapisie i po cofnięciu (Edge zaktualizował się w trakcie). Wynik: przed zapisem „Save time and money with Shopping in Microsoft Edge” włączone i aktywne; po zapisie wyłączone, nieaktywne, obok „This setting is managed by your organization.”; po cofnięciu znowu włączone i aktywne. W `edge://policy` każda z trzech polityk: `false`, Platform, Device, Mandatory, status OK.
- **Pro** (angielski Windows), 2026-11-07. Ta sama metoda i ten sam wynik; Edge 152.0.4191.66 we wszystkich fazach.
- Skutek pokazało tylko ustawienie zakupów, czyli `EdgeShoppingAssistantEnabled`. Dla `ShowRecommendationsEnabled` i `SpotlightExperiencesAndRecommendationsEnabled` nie było monitów, banerów ani osobnego ustawienia, więc ich skutku nie obserwowano (status OK w `edge://policy`, działanie według stron Microsoftu).
- Strony `edge://settings` i `edge://newtab` nie pokazały różnic, mimo że polityki miały status OK. Strona główna ustawień w tej wersji Edge nie ma ustawienia zakupów.
- Nie sprawdzono: samych podpowiedzi zakupowych na stronie sklepu (porównania cen, kupony).
- Nie sprawdzono: profilu Edge zalogowanego kontem Microsoft.
