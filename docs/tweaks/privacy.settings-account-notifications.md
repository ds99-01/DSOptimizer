# privacy.settings-account-notifications – Wyłącz powiadomienia o koncie w Ustawieniach

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Przełącznik „Pokaż powiadomienia w ustawieniach” zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\SystemSettings\AccountNotifications` (w silniku `HKU\<SID zalogowanego>`), wartość `EnableAccountNotifications`, **DWord**, ustawiana na `0`; `scope=user`.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, 2026-10-21: klucz `AccountNotifications` istnieje, `EnableAccountNotifications` **brak** (przełącznik włączony).

## Detekcja i undo
- Detekcja: wszystkie wartości z sekcji „Co zmienia” równe zapisanym -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie); `original` z katalogu to tylko fallback.
- Klucz `AccountNotifications` istniał przed apply i zostaje.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`.
- Bez ostrzeżeń w katalogu. Pozycja nie blokuje przełącznika (zapisuje jego wartość, nie politykę).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt, a po cofnięciu stan był taki jak przed zmianą. Klucz `AccountNotifications` został, HKCU Administratora bez zmian.

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), 2026-10-21. Metoda: przełącznik „Pokaż powiadomienia w ustawieniach” w Ustawieniach (UI Automation) po zapisie do rejestru. Wynik: przełącznik „wyłączone”; po cofnięciu „włączone” (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).
