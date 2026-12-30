# privacy.search-web-results – Wyłącz wyniki z internetu w wyszukiwaniu Windows

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Test na VM 26H2 (Home i Pro) pokazał realny skutek. Brak dokumentacji MS dla obu wartości, dowód: test na VM (obserwacja niżej).

W wydaniach po 4.0.8 pozycja ustawia dwie wartości. Do 4.0.8 była tylko `IsGlobalWebSearchProviderToggleEnabled`, a ta steruje przełącznikiem, który Windows pokazuje w Europejskim Obszarze Gospodarczym (EOG). Na VM z regionem USA nic nie zmieniała, także po ponownym uruchomieniu. `BingSearchEnabled` = 0 wyłącza wyniki Bing w regionie USA i PL.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Search` (w silniku `HKU\<SID zalogowanego>`), wartość `BingSearchEnabled`, **DWord**, ustawiana na `0`; `scope=user`. Główna wartość: działa w EOG i poza nim. Skutek uboczny: ze strony startowej wyszukiwania znikają wyróżnienia (obrazek dnia, quiz, popularne wyszukiwania).
- `HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings` (w silniku `HKU\<SID zalogowanego>`), wartość `IsGlobalWebSearchProviderToggleEnabled`, **DWord**, ustawiana na `0`; `scope=user`. To stan przełącznika „Zezwalaj aplikacjom wyszukiwania na wyświetlanie wyników” (Prywatność > Wyszukaj).
- `IsGlobalWebSearchProviderToggleEnabled` wyłącza w EOG wszystkich dostawców wyników z sieci i zostaje w pozycji, żeby przełącznik w Ustawieniach pokazywał ten sam stan. Żadna z wartości nie blokuje przełącznika i nie rusza pola wyszukiwania Eksploratora.
- Skutek jest od razu: wyniki z internetu znikają zaraz po zastosowaniu, bez restartu Eksploratora i bez ponownego logowania (pomiar 2026-12-28 na Pro i Home). Apply niczego nie restartuje, a pozycja nie ma pola `effectAfter`.

### Działające alternatywy (opisane, bez własnych pozycji katalogu)
Obie dały ten sam efekt (wyniki Bing znikają) na Home i Pro z regionem PL, po restarcie Eksploratora:
- `...\SearchSettings\WebSearchProviders`, wartość `Microsoft.BingSearch_8wekyb3d8bbwe!App` = DWORD 0 (domyślnie 1): węższa, tylko dostawca Bing.
- `HKCU\Software\Policies\Microsoft\Windows\Explorer` `DisableSearchBoxSuggestions` = DWORD 1: polityka; według MS wyłącza też historię pola wyszukiwania Eksploratora.

Na VM z regionem USA (2026-11-16) `DisableSearchBoxSuggestions` zadziałała dopiero po ponownym zalogowaniu.

Nie działają (patrz osobne dokumenty): `ConnectedSearchUseWeb` (`privacy.search-connected-web.md`), `DisableWebSearch` (`privacy.search-disable-web-search.md`).

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457): przełącznik w Ustawieniach, zapis przez API rejestru, wyniki wyszukiwania dla frazy „pogoda”.
- Test na VM 26H2 Home, angielskiej z regionem USA i polskiej z regionem PL, 2026-11-16 (build 26300.9457): zapis przez API rejestru, wyniki wyszukiwania przed i po, także po ponownym uruchomieniu.
- Test na VM 26H2 Pro (angielski Windows) i Home (polski Windows), 2026-12-28 (build 26300.10251): zmiana programem 4.0.9, wyniki wyszukiwania zaraz po zastosowaniu.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, 2026-10-21: klucz `Search` istnieje, `BingSearchEnabled` **brak wartości**; klucz `SearchSettings` istnieje, `IsGlobalWebSearchProviderToggleEnabled` **brak wartości** (przełącznik włączony); `WebSearchProviders\Microsoft.BingSearch_8wekyb3d8bbwe!App` = 1.

## Detekcja i undo
- Detekcja: obie wartości = DWORD 0 -> `Applied`; brak którejś wartości lub inna wartość -> `NotApplied`. Kto zastosował pozycję w 4.0.8, zobaczy ją po aktualizacji jako niezastosowaną, bo brakuje `BingSearchEnabled`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie; klucze `Search` i `SearchSettings` istniały przed apply i zostają); `original` = `<RemoveEntry>` to tylko fallback.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`.
- Bez ostrzeżeń w katalogu. Uwaga w katalogu: „Z ekranu wyszukiwania znikają też obrazek dnia, quiz i popularne wyszukiwania.”
- W EOG pozycja wyłącza wszystkich dostawców wyników z sieci.
- Nie sprawdzano: konta Microsoft i regionu USA na edycji Pro.

## Test VM
Windows 11 26H2 (build 26300.9457):
- Obie wartości, 2026-11-16: **Passed** na angielskim Pro, polskim Pro i angielskim Home. Klucze `Search` i `SearchSettings` zostają po cofnięciu, HKCU Administratora bez zmian.
- Wcześniejsza wersja pozycji (sama wartość `IsGlobalWebSearchProviderToggleEnabled`), Home i Pro, 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Szczegóły z 2026-10-21: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt, a po cofnięciu stan był taki jak przed zmianą.

## Obserwacja skutku
- **Pro** (angielski Windows, fraza „weather”) i **Home** (polski Windows, fraza „pogoda”), 2026-12-28, build 26300.10251, z siecią. Metoda: zmiana programem 4.0.9, zrzut wyników wyszukiwania przed zmianą, zaraz po zastosowaniu, po restarcie Eksploratora i po ponownym zalogowaniu. Wynik na obu taki sam: wyniki z internetu znikają od razu po zastosowaniu i nie wracają w kolejnych krokach.
- **Region USA** (Home, angielski Windows), 2026-11-16. Metoda: zrzuty wyników wyszukiwania przed zapisem i po nim. Wynik: `IsGlobalWebSearchProviderToggleEnabled` = 0 nic nie zmienia, także po ponownym uruchomieniu. Po `BingSearchEnabled` = 0 wyniki z internetu znikają od razu i nie wracają po ponownym uruchomieniu. Ten sam wynik dla `BingSearchEnabled` w regionie PL (Home, polski Windows).
- **Home** i **Pro** (ten sam wynik), polski Windows, 2026-10-21. Metoda: zrzuty wyników wyszukiwania (Win+S) dla frazy „pogoda” po zapisie do rejestru i restarcie Eksploratora oraz SearchHost. Wynik: znika sekcja „Microsoft Bing sugestie internetowe” i karta „Microsoft Bing”; po cofnięciu sekcja wraca.
