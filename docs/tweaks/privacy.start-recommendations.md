# privacy.start-recommendations – Wyłącz porady i propozycje aplikacji w menu Start

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Przełącznik zaleceń w Start zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano). W menu Start nie było treści tego typu, więc zmiany w menu nie widać.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` (w silniku `HKU\<SID zalogowanego>`), wartość `Start_IrisRecommendations`, **DWord**, ustawiana na `0`; `scope=user`.
- Ustawienia pokazują nowy stan od razu; widok menu Start (według obserwacji na VM po restarcie Eksploratora i zabiciu SearchHost oraz StartMenuExperienceHost) katalog opisuje jako widoczny po ponownym zalogowaniu. Apply nie restartuje niczego; czy sam `tools.restart-explorer` wystarcza, nie sprawdzano (uwaga: „sam restart Eksploratora może nie wystarczyć”).
- Pozycja nie chowa sekcji „Proponowane” („Ostatnie”) z ostatnimi plikami: robi to `privacy.start-recommended-section`.
- Na Home po pierwszym restarcie z siecią włączyła się nowa wersja menu Start; wartość rejestru się nie zmienia.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Test na VM 26H2 Pro, 2026-12-27/28 (build 26300.10251, konto lokalne): menu Start i przełącznik w Ustawieniach po zapisie.
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, 2026-10-21: klucz `Explorer\Advanced` istnieje, `Start_IrisRecommendations` **brak** (przełącznik włączony).

## Detekcja i undo
- Detekcja: wszystkie wartości z sekcji „Co zmienia” równe zapisanym -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie); `original` z katalogu to tylko fallback.
- Klucz `Explorer\Advanced` istniał przed apply i zostaje.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`.
- Bez ostrzeżeń w katalogu. Uwaga w katalogu: „Zmiana zadziała po ponownym zalogowaniu; sam restart Eksploratora może nie wystarczyć.”
- Skutku samego restartu Eksploratora (`tools.restart-explorer`) nie sprawdzano. Nie sprawdzono na 25H2.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt, a po cofnięciu stan był taki jak przed zmianą. Klucz `Explorer\Advanced` został, HKCU Administratora bez zmian.

## Obserwacja skutku
- **Pro** (angielski Windows) i **Home** (polski Windows), 2026-12-28, build 26300.10251, z siecią. Metoda: zmiana programem 4.0.9, zrzut menu Start przed zmianą, zaraz po zastosowaniu, po restarcie Eksploratora i po ponownym zalogowaniu. Wynik: skutku nie widać, bo już przed zmianą w menu Start nie było żadnych porad ani propozycji. Dlatego pozycja nie ma pola `effectAfter`, a uwaga o ponownym zalogowaniu zostaje.
- **Pro** (angielski Windows), 2026-12-27/28, build 26300.10251. Wynik: odznacza się tylko „Show tips and app recommendations” w ustawieniach menu Start, a sekcja „Recent” z ostatnimi plikami zostaje. Na Home z tym buildem nie mierzono.
- **Home** i **Pro** (ten sam wynik), polski Windows, 2026-10-21. Metoda: przełącznik zaleceń w Ustawieniach (Personalizacja > Start; UI Automation) po zapisie do rejestru i restarcie Eksploratora. Wynik: przełącznik „wyłączone”; w menu Start nie było treści tego typu, więc zmiany w menu nie widać (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).
