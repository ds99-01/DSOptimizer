# privacy.windows-tips – Wyłącz porady i sugestie Windows

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Pole „Uzyskaj porady i sugestie podczas korzystania z systemu Windows” zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan pola (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager` (w silniku `HKU\<SID zalogowanego>`), wartość `SubscribedContent-338389Enabled`, **DWord**, ustawiana na `0`; `scope=user`.
- Pole jest w System > Powiadomienia > Ustawienia dodatkowe.
- Polityka `DisableSoftLanding` nie dała skutku (pole dalej zaznaczone), patrz `privacy.soft-landing.md`.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, 2026-10-21: `SubscribedContent-338389Enabled` = **1** (pole zaznaczone); `original` w katalogu = 1.

## Detekcja i undo
- Detekcja: wszystkie wartości z sekcji „Co zmienia” równe zapisanym -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie); `original` z katalogu to tylko fallback.
- Klucz `ContentDeliveryManager` istniał przed apply i zostaje.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`.
- Bez ostrzeżeń w katalogu. Pozycja nie blokuje pola (zapisuje jego wartość, nie politykę); nadal można je zmieniać ręcznie.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt, a po cofnięciu stan był taki jak przed zmianą. Wróciła wartość 1 sprzed zmiany, HKCU Administratora bez zmian.

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), 2026-10-21. Metoda: pole „Uzyskaj porady i sugestie podczas korzystania z systemu Windows” w Ustawieniach (UI Automation) po zapisie do rejestru. Wynik: pole odznaczone; po cofnięciu zaznaczone (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).
