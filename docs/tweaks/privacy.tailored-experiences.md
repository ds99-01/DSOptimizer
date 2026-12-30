# privacy.tailored-experiences – Wyłącz spersonalizowane oferty

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Przełącznik „Spersonalizowane oferty” zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził zgodność przełącznika z wartością (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy` (w silniku `HKU\<SID zalogowanego>`), wartość `PersonalizedOffersEnabled`, **DWord**, ustawiana na `0`; `scope=user`.
- Włączenie przełącznika zapisuje `1`.

### Działająca alternatywa (opisana, bez własnej pozycji katalogu)
`HKCU\Software\Policies\Microsoft\Windows\CloudContent`, `DisableTailoredExperiencesWithDiagnosticData` = DWORD 1: na Home i Pro pokazuje baner „zarządza organizacja” i wyszarza przełącznik „Spersonalizowane oferty”. Nie wchodzi do katalogu, bo odbiera użytkownikowi możliwość przełączenia (nie odbieramy wyboru).

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, 2026-10-21: klucz `Privacy` istnieje, `PersonalizedOffersEnabled` **brak** (przełącznik wyłączony). Detekcja (wartość = DWORD 0) pokaże więc `NotApplied`, choć przełącznik jest już wyłączony; apply zapisuje jawne `0`.

## Detekcja i undo
- Detekcja: wszystkie wartości z sekcji „Co zmienia” równe zapisanym -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie); `original` z katalogu to tylko fallback.
- Klucz `Privacy` istniał przed apply i zostaje.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`.
- Bez ostrzeżeń w katalogu. Uwaga w katalogu: „Na nowej instalacji Windows przełącznik tych ofert jest zwykle już wyłączony.”

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt, a po cofnięciu stan był taki jak przed zmianą. Wartość `PersonalizedOffersEnabled` po cofnięciu znowu nie istnieje, klucz `Privacy` został.

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), 2026-10-21. Metoda: przełącznik „Spersonalizowane oferty” w Ustawieniach (UI Automation) po zapisie do rejestru. Wynik: przełącznik zgodny z zapisaną wartością (brak wartości = wyłączony, `1` = włączony; dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).
