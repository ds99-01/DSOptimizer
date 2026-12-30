# privacy.settings-suggestions – Wyłącz rekomendacje i oferty w Ustawieniach

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Przełącznik „Rekomendacje i oferty w ustawieniach” (Prywatność) przełącza się trzema wartościami; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager` (w silniku `HKU\<SID zalogowanego>`), trzy wartości **DWord** ustawiane na `0`: `SubscribedContent-338393Enabled`, `SubscribedContent-353694Enabled`, `SubscribedContent-353696Enabled`; `scope=user`.
- Po zapisie trzech wartości przełącznik pokazuje „wyłączone”; zapis `1` = „włączone”.
- Apply niczego nie restartuje i restart nie jest potrzebny.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, 2026-10-21: klucz `ContentDeliveryManager` istnieje, wszystkie trzy wartości **brak** (przełącznik włączony).

## Detekcja i undo
- Detekcja: wszystkie wartości z sekcji „Co zmienia” równe zapisanym -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie); `original` z katalogu to tylko fallback.
- Klucz `ContentDeliveryManager` istniał przed apply i zostaje.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`.
- Bez ostrzeżeń w katalogu. Pozycja nie blokuje przełącznika (zapisuje jego wartości, nie politykę).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt, a po cofnięciu stan był taki jak przed zmianą. Klucz `ContentDeliveryManager` został, HKCU Administratora bez zmian.

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), 2026-10-21. Metoda: przełącznik „Rekomendacje i oferty w ustawieniach” w Ustawieniach (UI Automation) po zapisie trzech wartości. Wynik: przełącznik „wyłączone”; po zapisie `1` „włączone” (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).
