# Zapisy z testów: pozycje `privacy.*`, część 2

Pełne zapisy z testów na VM z okresu od 2026-10-21 do 2026-12-28 (Windows 11 26H2, buildy 26300.9457 i 26300.10251) dla pozycji od
`privacy.recall` do `privacy.windows-tips`. Fragmenty są wycięte dosłownie z opisów pozycji `docs/tweaks/privacy.*.md` 2026-12-30, gdy opisy
skrócono. Każda sekcja to jedna pozycja, a śródtytuły to sekcje opisu, z których pochodzi tekst. Aktualny opis pozycji jest w jej pliku
w `docs/tweaks`; tutaj są zdania w brzmieniu sprzed skrócenia.

## privacy.recall

### Werdykt 26H2
nie wchodzi: nie dowiedziono (VM bez NPU, funkcja niedostępna). Dotyczy obu wartości: `AllowRecallEnablement` i `DisableAIDataAnalysis` (migawki). To nie jest dowód braku skutku na sprzęcie z NPU, tylko brak możliwości sprawdzenia na naszych VM.

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: odczyt stanu funkcji `Recall`, strony w Ustawieniach, zapis polityk przez API rejestru i restart VM. Wynik: **brak skutku do pokazania**, funkcja `Recall` = `DisabledWithPayloadRemoved` przed zmianą i po restarcie VM, w Ustawieniach nie ma strony Recall (VM bez NPU).
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik. Migawki (`DisableAIDataAnalysis`): także brak skutku do pokazania, bo funkcja jest niedostępna.

## privacy.recommended-personalized-sites

### Werdykt 26H2
nie wchodzi: nie do zaobserwowania (konto lokalne, brak witryn w sekcji), a skutek zawiera się w pozycji `privacy.start-recommended-section`, która chowa całą sekcję „Proponowane”.

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki, przegląd sekcji Polecane po restarcie Eksploratora. Wynik: **nie do zaobserwowania**, bo konto lokalne nie ma witryn w sekcji.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.search-connected-web

### Werdykt 26H2
nie wchodzi: brak skutku na 26H2. Po ustawieniu `ConnectedSearchUseWeb` = 0 Bing dalej jest w wynikach wyszukiwania. Działające mechanizmy opisuje `privacy.search-web-results.md`.

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki przez API rejestru, restart Eksploratora i SearchHost, wyniki wyszukiwania dla frazy „pogoda”. Wynik: **brak skutku**, Bing dalej w wynikach.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.search-disable-web-search

### Werdykt 26H2
nie wchodzi: brak skutku na 26H2. Po ustawieniu `DisableWebSearch` = 1 Bing dalej jest w wynikach wyszukiwania. Działające mechanizmy opisuje `privacy.search-web-results.md`.

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki przez API rejestru, restart Eksploratora i SearchHost, wyniki wyszukiwania dla frazy „pogoda”. Wynik: **brak skutku**, Bing dalej w wynikach.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.search-highlights

### Werdykt 26H2
nie wchodzi: brak skutku do pokazania. Strona główna wyszukiwania (Win+S) nie ma wyróżnień już przed zmianą, a w Ustawieniach nie ma przełącznika.

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zrzut strony głównej wyszukiwania (Win+S) i przegląd Ustawień przed i po zapisie polityki oraz restarcie Eksploratora. Wynik: **brak skutku do pokazania**, wyróżnień nie ma ani przed, ani po; w Ustawieniach brak przełącznika.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.search-web-results

### Werdykt 26H2
Od 2026-11-16 (do wydania po 4.0.8) pozycja ustawia dwie wartości. Do 4.0.8 była tylko `IsGlobalWebSearchProviderToggleEnabled`, a ta steruje przełącznikiem, który Windows pokazuje w Europejskim Obszarze Gospodarczym (EOG). Na VM z regionem USA nic nie zmieniała, także po ponownym uruchomieniu. `BingSearchEnabled` = 0 wyłącza wyniki Bing w regionie USA i PL.

### Co zmienia
`BingSearchEnabled` była tu alternatywą do 4.0.8; od 2026-11-16 jest wartością pozycji (wyżej). Na VM z regionem USA (2026-11-16) `DisableSearchBoxSuggestions` zadziałała dopiero po ponownym zalogowaniu.

### Źródła
- Test na VM 26H2 `DSO-EN-Home` z regionem USA i `DSO-PL-Home` z regionem PL, 2026-11-16 (build 26300.9457): zapis przez API rejestru, wyniki wyszukiwania przed i po, także po ponownym uruchomieniu.
- Test na VM 26H2 `DSO-EN-Pro` i `DSO-PL-Home`, 2026-12-28 (build 26300.10251): zmiana programem 4.0.9, wyniki wyszukiwania zaraz po zastosowaniu.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: klucz `Search` istnieje, `BingSearchEnabled` **brak wartości**; klucz `SearchSettings` istnieje, `IsGlobalWebSearchProviderToggleEnabled` **brak wartości** (przełącznik włączony); `WebSearchProviders\Microsoft.BingSearch_8wekyb3d8bbwe!App` = 1.

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): w EOG pozycja wyłącza wszystkich dostawców wyników z sieci. Nie sprawdzano: konta Microsoft i regionu USA na edycji Pro.

### Test VM
Przebieg VM z 2026-11-16 (build 26300.9457) po dodaniu `BingSearchEnabled`: `DSO-EN-Pro`, `DSO-PL-Pro` i `DSO-EN-Home`, na każdej **Passed** (12 z 12): przypadek `privacy-search-web-results` z obiema wartościami, klucze `Search` i `SearchSettings` zostają po undo, HKCU Administratora bez zmian. Przebieg obejmował tylko ten przypadek.
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-search-web-results`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-search-web-results` (`Flow=Full`) w `tests/vm/cases.psd1` (`NotWrittenTo` dla `HKCU` procesu Administratora, bo pozycja jest per użytkownik). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). HKCU Administratora bez zmian (`NotWrittenTo`), klucz `SearchSettings` został. Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Pro** (`DSO-EN-Pro`, fraza „weather”) i **Home** (`DSO-PL-Home`, fraza „pogoda”), 2026-12-28, build 26300.10251, sieć podłączona. Metoda: zmiana programem 4.0.9, zrzut wyników wyszukiwania przed zmianą, zaraz po zastosowaniu, po restarcie Eksploratora i po ponownym zalogowaniu. Wynik na obu taki sam: wyniki z internetu znikają od razu po zastosowaniu i nie wracają w kolejnych krokach.
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zrzuty ekranu wyników wyszukiwania (Win+S) dla frazy „pogoda” w sesji `dso`, po zapisie przez API rejestru i restarcie Eksploratora oraz SearchHost. Wynik: znika sekcja „Microsoft Bing sugestie internetowe” i karta „Microsoft Bing” w wynikach; po cofnięciu sekcja wraca.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.
- **Region USA** (`DSO-EN-Home`), 2026-11-16. Metoda: zrzuty wyników wyszukiwania przed i po zapisie. Wynik: `IsGlobalWebSearchProviderToggleEnabled` = 0 nic nie zmienia, także po ponownym uruchomieniu; po `BingSearchEnabled` = 0 wyniki z internetu znikają od razu i nie wracają po ponownym uruchomieniu. Ten sam wynik dla `BingSearchEnabled` w regionie PL (`DSO-PL-Home`).

## privacy.settings-365-ads

### Werdykt 26H2
nie wchodzi: brak obserwowanego skutku na Home i Pro. Karty konta Microsoft na stronie głównej Ustawień zostały po zapisie polityki i po restarcie VM; nie sprawdzono edycji Enterprise i Education, dla których Microsoft podaje tę politykę, ani karty „Back up your PC to Microsoft account” po restarcie VM (w tym przebiegu karty nie było w żadnej fazie).

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucza `HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent` i wartości `DisableConsumerAccountStateContent` **brak**.

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: zapis polityki przez API rejestru, strona główna Ustawień (`ms-settings:` w świeżym oknie) przed zapisem, po zapisie i po cofnięciu (20:21–20:22, z siecią), potem powtórka z restartem VM po zapisie i po cofnięciu (21:32–21:35, bez sieci). Wynik: **brak skutku**. Karty „Back up your PC to Microsoft account” i „It’s all here with Microsoft account” są przed zapisem, po zapisie i po cofnięciu. W powtórce z restartem karta „It’s all here with Microsoft account” jest we wszystkich fazach, a karty „Back up your PC to Microsoft account” nie było w żadnej fazie, więc dla niej wynik po restarcie jest nieodczytany.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda i ten sam wynik.

## privacy.settings-account-notifications

### Werdykt 26H2
Portować: przełącznik „Pokaż powiadomienia w ustawieniach” zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: klucz `AccountNotifications` istnieje, `EnableAccountNotifications` **brak** (przełącznik włączony).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-settings-account-notifications`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-settings-account-notifications` (`Flow=Full`) w `tests/vm/cases.psd1` (`NotWrittenTo` dla `HKCU` procesu Administratora, bo pozycja jest per użytkownik; `KeyPresentAfterUndo`, bo klucz istnieje na świeżej instalacji). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). HKCU Administratora bez zmian, klucz `AccountNotifications` został (`KeyPresentAfterUndo`). Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: przełącznik „Pokaż powiadomienia w ustawieniach” w Ustawieniach (UI Automation) po zapisie przez API. Wynik: przełącznik „wyłączone”; po cofnięciu „włączone”. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.settings-suggestions

### Werdykt 26H2
Portować: przełącznik „Rekomendacje i oferty w ustawieniach” (Prywatność) przełącza się trzema wartościami; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.

### Co zmienia
- Apply nie restartuje niczego i niczego nie wymaga restartować.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: klucz `ContentDeliveryManager` istnieje, wszystkie trzy wartości **brak** (przełącznik włączony).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-settings-suggestions`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-settings-suggestions` (`Flow=Full`) w `tests/vm/cases.psd1` (`NotWrittenTo` dla `HKCU` procesu Administratora, bo pozycja jest per użytkownik; `KeyPresentAfterUndo`, bo klucz istnieje na świeżej instalacji). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). HKCU Administratora bez zmian, klucz `ContentDeliveryManager` został (`KeyPresentAfterUndo`). Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: przełącznik „Rekomendacje i oferty w ustawieniach” w Ustawieniach (UI Automation) po zapisie trzech wartości przez API. Wynik: przełącznik „wyłączone”; zapis `1` = „włączone”. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.soft-landing

### Werdykt 26H2
nie wchodzi: brak skutku: pole porad dalej aktywne i zaznaczone. Porady wyłącza pozycja `privacy.windows-tips` (pole w ustawieniach powiadomień).

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki, przegląd pola porad w Ustawieniach. Wynik: **brak skutku**, pole „Uzyskaj porady i sugestie…” dalej aktywne i zaznaczone.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.spotlight

### Werdykt 26H2
Portować jako pozycję **niesugerowaną** z ostrzeżeniem (decyzja z 2026-10-21). Skutek jest: tło pulpitu przestaje być zdjęciem dnia. Cofnięcie usuwa politykę, ale tła „W centrum uwagi Windows” nie przywraca (dlatego pozycja wcześniej wypadła). Ostrzeżenie w katalogu mówi, że zdjęcia dnia trzeba wybrać ponownie w Ustawienia > Personalizacja > Tło.

### Źródła
- MS (ADMX/CSP `Experience/AllowWindowsSpotlight`) podaje tę politykę jako ❌ Pro, ✅ Enterprise/Education; na VM 26H2 skutek na pulpicie był jednak taki sam na Home i Pro, więc liczy się obserwacja (zasada dowodu).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): skutku na ekranie blokady na Home i Pro nie sprawdzono; opis Microsoftu obejmuje też ekran blokady, ale wymienia tylko Enterprise i Education.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-spotlight`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-spotlight` (`Flow=Full`) w `tests/vm/cases.psd1` (`NotWrittenTo` dla `HKCU` procesu Administratora, bo pozycja jest per użytkownik; `KeyAbsentAfterUndo`, bo klucz `CloudContent` użytkownika nie istnieje na świeżej instalacji). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1` z samym tym przypadkiem): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony (12/0)**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, zapis trafił do HKU zalogowanego, nie do HKCU procesu, klucz `CloudContent` po undo nie istnieje, stan końcowy = stan przed. Przypadek sprawdza rejestr, nie tło (tło: obserwacja niżej).

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zrzuty tła pulpitu i Ustawień przed zapisem polityki, po zapisie i po cofnięciu. Wynik: tło przełącza się z „W centrum uwagi Windows” na „Obraz” (znika ikona „Dowiedz się więcej o tym zdjęciu”); **po cofnięciu tło zostaje „Obraz”**. Ekranu blokady nie dało się sprawdzić (nieaktywowany Windows blokuje personalizację).
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.spotlight-settings

### Werdykt 26H2
nie wchodzi: brak skutku do pokazania.

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki, przegląd Ustawień, restart VM. Wynik: **brak skutku**, także po restarcie VM.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.spotlight-third-party

### Werdykt 26H2
nie wchodzi: brak skutku do pokazania.

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki, przegląd Start i Ustawień. Wynik: **brak skutku**.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.start-account-notifications

### Werdykt 26H2
Portować: przełącznik „Pokaż powiadomienia związane z kontem” (Personalizacja > Start) zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `Explorer\Advanced` istnieje, `Start_AccountNotifications` **brak** (przełącznik włączony).

### Detekcja i undo
- Klucz `Explorer\Advanced` istniał przed apply i zostaje (`KeyPresentAfterUndo`).

### Test VM
Przypadek `privacy-start-account-notifications` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: strona `ms-settings:personalization-start` w świeżym oknie Ustawień (UI Automation, zrzuty), przełącznik „Show account-related notifications” („Pokaż powiadomienia związane z kontem” w polskim Windows) przed zapisem, po zapisie, po restarcie Eksploratora i po cofnięciu. Wynik: przed zapisem włączony (wartości brak); po zapisie wyłączony, tak samo po restarcie Eksploratora; po cofnięciu włączony. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda i ten sam wynik.
- Cofnięcie w teście przywróciło wartość 1, bo przed zapisem pozycji przełącznik był już raz przełączany w obie strony (odczyt mechanizmu); stan „brak wartości = przełącznik włączony” widać w odczycie sprzed przełączania.

## privacy.start-recommendations

### Werdykt 26H2
Portować: przełącznik zaleceń w Start zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano (w menu Start nie było treści tego typu, więc zmiany w menu nie widać).

### Co zmienia
- Uwaga do testów UI: na Home po pierwszym restarcie z siecią włączyła się nowa wersja menu Start (w Ustawieniach `AutomationId` pola to `SystemSettings_Start_IrisRecommendations_CheckBox` zamiast `_ToggleSwitch`); wartość rejestru się nie zmienia.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: klucz `Explorer\Advanced` istnieje, `Start_IrisRecommendations` **brak** (przełącznik włączony).

### Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true` (zostaje sugerowana).
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): skutku samego restartu Eksploratora (`tools.restart-explorer`) nie sprawdzano. Nie sprawdzono na 25H2.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-start-recommendations`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-start-recommendations` (`Flow=Full`) w `tests/vm/cases.psd1` (`NotWrittenTo` dla `HKCU` procesu Administratora, bo pozycja jest per użytkownik; `KeyPresentAfterUndo`, bo klucz istnieje na świeżej instalacji). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). HKCU Administratora bez zmian, klucz `Explorer\Advanced` został (`KeyPresentAfterUndo`). Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, sieć podłączona. Metoda: zmiana programem 4.0.9, zrzut menu Start przed zmianą, zaraz po zastosowaniu, po restarcie Eksploratora i po ponownym zalogowaniu. Wynik: skutku nie widać, bo już przed zmianą w menu Start nie było żadnych porad ani propozycji. Dlatego pozycja nie ma pola `effectAfter`, a ostrzeżenie zostaje.
- **Pro** (`DSO-EN-Pro`), 2026-12-27/28, build 26300.10251. Wynik: odznacza się tylko „Show tips and app recommendations” w ustawieniach menu Start, a sekcja „Recent” z ostatnimi plikami zostaje. Na Home z tym buildem nie mierzono.
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: przełącznik zaleceń w Ustawieniach (Personalizacja > Start; UI Automation) po zapisie przez API i restarcie Eksploratora. Wynik: przełącznik „wyłączone”; w menu Start nie było treści tego typu, więc zmiany w menu nie widać. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.start-recommended-section

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: wartość `HideRecommendedSection` **brak** i **brak klucza** `...\Policies\Microsoft\Windows\Explorer` (klucz nadrzędny `...\Policies\Microsoft\Windows` istnieje).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): Ustawienia po zmianie dalej pokazują włączony i aktywny przełącznik „Ostatnie”, bez informacji o zasadach (build 26300.10251). Nie sprawdzono na 25H2 ani z kontem Microsoft.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-start-recommended-section`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-start-recommended-section` (`Flow=Full`) w `tests/vm/cases.psd1` (`KeyAbsentAfterUndo` dla klucza `Policies\...\Explorer` użytkownika, `NotWrittenTo` dla `HKCU` procesu Administratora). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Klucz `Policies\Microsoft\Windows\Explorer` użytkownika utworzony przez apply po undo nie istnieje (`KeyAbsentAfterUndo`), HKCU Administratora bez zmian. Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Pro** (`DSO-EN-Pro`), 2026-12-27/28, build 26300.10251, nowsze menu Start (sekcja „Recent”). Metoda: sekcja wypełniona nowymi skrótami i otwartymi plikami, zrzut menu Start przy każdym stanie. Wynik: zaraz po zapisie sekcja jeszcze jest, po restarcie Eksploratora znika, po ponownym zalogowaniu dalej jej nie ma.
- **Home** (`DSO-PL-Home`), 2026-12-27/28, build 26300.10251, nowsze menu Start (sekcja „Ostatnie”). Ta sama metoda. Wynik: zaraz po zapisie sekcja jeszcze jest, po restarcie Eksploratora znika, a po samym ponownym zalogowaniu też znika.
- **Home** (`DSO-PL-Home`), 2026-12-27/28, build 26300.9457 (sekcja „Proponowane”): znika po restarcie Eksploratora.
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9: sekcja znika po restarcie Eksploratora, a po cofnięciu i kolejnym restarcie wraca.
Wcześniejsze obserwacje:
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zrzut menu Start przed i po zapisie polityki oraz restarcie Eksploratora, a także po restarcie VM. Wynik: sekcja „Proponowane” znika z Start (po restarcie Eksploratora i po restarcie VM); po cofnięciu wraca.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.start-track-progs

### Werdykt 26H2
Portować: przełącznik „Popraw wyniki uruchamiania i wyszukiwania” (strona `ms-settings:privacy-general`) zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika, a pole „Pokaż najczęściej używane aplikacje” (Personalizacja > Start) robi się nieaktywne. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `Explorer\Advanced` istnieje, `Start_TrackProgs` **brak** (przełącznik włączony; pole „Pokaż najczęściej używane aplikacje” wyłączone, ale aktywne).

### Detekcja i undo
- Klucz `Explorer\Advanced` istniał przed apply i zostaje (`KeyPresentAfterUndo`).

### Ryzyka i ostrzeżenia
- `risk=caution`, `suggested=false`: pozycja nie jest sugerowana, bo wyłącza funkcję „Pokaż najczęściej używane aplikacje”; kto chce wyłączyć poprawianie wyników, zaznacza ją sam. Po zapisie pole „Pokaż najczęściej używane aplikacje” jest nieaktywne (w odczycie UI Automation `Enabled` = false na Home i Pro), czyli lista najczęściej używanych aplikacji w Start przestaje być dostępna; po cofnięciu pole znowu jest aktywne.

### Test VM
Przypadek `privacy-start-track-progs` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07, 20:24–20:26. Metoda: strony `ms-settings:privacy-general` i `ms-settings:personalization-start` w świeżym oknie Ustawień (UI Automation, zrzuty), przełącznik „Improve Start and search results” („Popraw wyniki uruchamiania i wyszukiwania” w polskim Windows) i pole „Show most used apps” („Pokaż najczęściej używane aplikacje”) przed zapisem, po zapisie i po cofnięciu. Wynik: przed zapisem przełącznik włączony (wartości brak), „Show most used apps” wyłączone i aktywne; po zapisie przełącznik wyłączony, „Show most used apps” wyłączone i nieaktywne; po cofnięciu przełącznik włączony, „Show most used apps” wyłączone i aktywne. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-EN-Pro`), 2026-11-07, 20:24–20:26. Ta sama metoda i ten sam wynik.
- Cofnięcie w teście przywróciło wartość 1, bo przed zapisem pozycji przełącznik był już raz przełączany w obie strony (odczyt mechanizmu); stan „brak wartości = przełącznik włączony” widać w odczycie sprzed przełączania.

## privacy.tailored-experiences

### Werdykt 26H2
Portować: przełącznik „Spersonalizowane oferty” zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził zgodność przełącznika z wartością. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: klucz `Privacy` istnieje, `PersonalizedOffersEnabled` **brak** (przełącznik wyłączony). Detekcja (wartość = DWORD 0) pokaże więc `NotApplied`, choć przełącznik jest już wyłączony; apply zapisuje jawne `0`.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-tailored-experiences`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-tailored-experiences` (`Flow=Full`) w `tests/vm/cases.psd1` (`NotWrittenTo` dla `HKCU` procesu Administratora, bo pozycja jest per użytkownik; `KeyPresentAfterUndo`, bo klucz istnieje na świeżej instalacji). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Po undo wartość `PersonalizedOffersEnabled` znowu nie istnieje, klucz `Privacy` został. Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: przełącznik „Spersonalizowane oferty” w Ustawieniach (UI Automation) po zapisie przez API. Wynik: przełącznik zgodny z zapisaną wartością (brak wartości = wyłączony, `1` = włączony). dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.toast-backup-reminder

### Werdykt 26H2
Portować jako pozycję **niesugerowaną**: zapis jednej wartości dodaje do listy nadawców powiadomień (System > Powiadomienia) systemowego nadawcę przypomnień o kopii zapasowej („Backup settings” w angielskim Windows) z wyłączonym przełącznikiem; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano. Niesugerowana, bo przestają działać przypomnienia o kopii zapasowej.

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucza `Windows.SystemToast.BackupReminder` i wartości `Enabled` **brak** (nadawcy nie ma na liście).

### Detekcja i undo
- Undo przywraca snapshot sprzed zmiany z journala: poprzednią wartość, a gdy jej nie było – usuwa ją razem z kluczem `Windows.SystemToast.BackupReminder`, jeśli utworzyło go apply (`KeyAbsentAfterUndo`); `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucza `Notifications\Settings` na świeżej VM zaraz po zalogowaniu nie było; Windows utworzył go po kilku minutach (w teście na VM razem z pierwszym powiadomieniem systemowym). Gdy istniał przed apply, zostaje po cofnięciu (`KeyPresentAfterUndo`); gdy apply go utworzył i jest pusty, cofnięcie usuwa go razem z kluczem nadawcy.

### Test VM
Przypadek `privacy-toast-backup-reminder` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-PL-Pro` (Professional) w pełnym przebiegu (917 zaliczonych, 0 błędów, 25 pominiętych). Na `DSO-EN-Home` (Core) i `DSO-EN-Pro` (Professional) pierwszy pełny przebieg (915 zaliczonych, 2 błędy, 25 pominiętych) dał dla tego przypadku błąd po cofnięciu zmiany. Przyczyną było założenie testu, nie działanie pozycji: test zakładał, że klucz `Notifications\Settings` istnieje przed zmianą, a na świeżej VM zaraz po zalogowaniu go nie było (Windows utworzył go po kilku minutach). Przypadek poprawiono tak, by sam zapewniał ten klucz przed zmianą; powtórzony na `DSO-EN-Home` (oba przypadki powiadomień) przeszedł: **Passed**, 0 błędów. Na `DSO-EN-Pro` poprawionego przypadku osobno nie powtarzano.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: strona `ms-settings:notifications` w świeżym oknie Ustawień (UI Automation, zrzuty), lista nadawców, przełącznik `Windows.SystemToast.BackupReminder1_ToggleSwitch`, przed zapisem, po zapisie i po cofnięciu. Wynik: przed zapisem nadawcy „Backup settings” na liście brak; po zapisie jest, przełącznik wyłączony; po cofnięciu znowu go brak. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda i ten sam wynik.

## privacy.toast-suggested

### Werdykt 26H2
Portować: zapis jednej wartości dodaje do listy nadawców powiadomień (System > Powiadomienia) systemowego nadawcę z sugestiami („Suggested” w angielskim Windows) z wyłączonym przełącznikiem; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucza `Windows.SystemToast.Suggested` i wartości `Enabled` **brak** (nadawcy nie ma na liście).

### Detekcja i undo
- Undo przywraca snapshot sprzed zmiany z journala: poprzednią wartość, a gdy jej nie było – usuwa ją razem z kluczem `Windows.SystemToast.Suggested`, jeśli utworzyło go apply (`KeyAbsentAfterUndo`); `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucza `Notifications\Settings` na świeżej VM zaraz po zalogowaniu nie było; Windows utworzył go po kilku minutach (w teście na VM razem z pierwszym powiadomieniem systemowym). Gdy istniał przed apply, zostaje po cofnięciu (`KeyPresentAfterUndo`); gdy apply go utworzył i jest pusty, cofnięcie usuwa go razem z kluczem nadawcy.

### Test VM
Przypadek `privacy-toast-suggested` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-PL-Pro` (Professional) w pełnym przebiegu (917 zaliczonych, 0 błędów, 25 pominiętych). Na `DSO-EN-Home` (Core) i `DSO-EN-Pro` (Professional) pierwszy pełny przebieg (915 zaliczonych, 2 błędy, 25 pominiętych) dał dla tego przypadku błąd po cofnięciu zmiany. Przyczyną było założenie testu, nie działanie pozycji: test zakładał, że klucz `Notifications\Settings` istnieje przed zmianą, a na świeżej VM zaraz po zalogowaniu go nie było (Windows utworzył go po kilku minutach). Przypadek poprawiono tak, by sam zapewniał ten klucz przed zmianą; powtórzony na `DSO-EN-Home` (oba przypadki powiadomień) przeszedł: **Passed**, 0 błędów. Na `DSO-EN-Pro` poprawionego przypadku osobno nie powtarzano.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: strona `ms-settings:notifications` w świeżym oknie Ustawień (UI Automation, zrzuty), lista nadawców, przełącznik `Windows.SystemToast.Suggested2_ToggleSwitch`, przed zapisem, po zapisie i po cofnięciu. Wynik: przed zapisem nadawcy „Suggested” na liście brak; po zapisie jest, przełącznik wyłączony; po cofnięciu znowu go brak. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda i ten sam wynik.

## privacy.welcome-experience

### Werdykt 26H2
nie wchodzi: brak tych ustawień w 26H2: w „Ustawieniach dodatkowych” (System > Powiadomienia) jest tylko pole porad (`privacy.windows-tips`). Nie ma więc czego przełączać ani czego obserwować.

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: przegląd System > Powiadomienia > Ustawienia dodatkowe (UI Automation). Wynik: jest tylko pole porad i sugestii; brak tych dwóch ustawień.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.widgets

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: `HKLM\SOFTWARE\Policies\Microsoft\Dsh` **brak klucza**, `AllowNewsAndInterests` **brak wartości** (Home i Pro identycznie).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): restart Eksploratora to pozycja `tools.restart-explorer`; przełącznik „Widżety” w Ustawieniach jest po zmianie wyszarzony (polityka go blokuje i nie da się tego uniknąć).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-widgets`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-widgets` (`Flow=Full`) w `tests/vm/cases.psd1`: `KeyAbsentAfterUndo` dla `HKLM\SOFTWARE\Policies\Microsoft\Dsh`. Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Klucz `Dsh` utworzony przez apply po undo nie istnieje (`KeyAbsentAfterUndo`). Osobny pomiar na VM z 2026-10-21 (zapis przez API i cofnięcie) przeszedł na Home i Pro.

### Obserwacja skutku
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9: przycisk znika z paska zadań po restarcie Eksploratora, po cofnięciu i kolejnym restarcie wraca.
- **Home** (`DSO-26H2-Home`, EditionID `Core`), 2026-10-21. Metoda: UI Automation Ustawień po `AutomationId`, zrzuty, klawisze Win+W w sesji `dso`. Wynik: po zapisie `AllowNewsAndInterests`=0 skrót Win+W nie otwiera tablicy; przełącznik „Widżety” w Ustawieniach jest wyszarzony i wyłączony; przycisk na pasku znika po restarcie Eksploratora (bez restartu tablica jest zablokowana, przycisk jeszcze widać). Po cofnięciu (wartość i klucz usunięte) Win+W znowu otwiera tablicę, przełącznik aktywny, przycisk wraca po restarcie Eksploratora.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.widgets-taskbar-da

### Werdykt 26H2
nie wchodzi: system blokuje zapis `TaskbarDa` (sterownik UCPD) dla każdego naszego procesu. Widżety wyłącza pozycja `privacy.widgets` (polityka maszynowa).

### Ryzyka i ostrzeżenia
Nie dotyczy. Pozycja nie weszła do katalogu.

### Test VM
Nie dotyczy (nie wchodzi): pozycji nie ma w katalogu, więc nie ma przypadku VM.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis przez .NET `RegistryKey` (jak API aplikacji) i z osobnego exe. Wynik: `UnauthorizedAccessException`, sterownik UCPD działa; przełącznik z Ustawień chowa przycisk, ale to zapis systemowy, którego nie możemy powtórzyć.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.windows-tips

### Werdykt 26H2
Portować: pole „Uzyskaj porady i sugestie podczas korzystania z systemu Windows” zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan pola. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: `SubscribedContent-338389Enabled` = **1** (pole zaznaczone); `original` w katalogu = 1.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-windows-tips`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-windows-tips` (`Flow=Full`) w `tests/vm/cases.psd1` (`NotWrittenTo` dla `HKCU` procesu Administratora, bo pozycja jest per użytkownik; `KeyPresentAfterUndo`, bo klucz istnieje na świeżej instalacji). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Wartość 1 sprzed apply wróciła ze snapshotu, HKCU Administratora bez zmian. Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: pole „Uzyskaj porady i sugestie podczas korzystania z systemu Windows” w Ustawieniach (UI Automation) po zapisie przez API. Wynik: pole odznaczone; po cofnięciu zaznaczone. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.
