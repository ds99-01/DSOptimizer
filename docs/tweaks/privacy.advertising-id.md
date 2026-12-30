# privacy.advertising-id – Wyłącz identyfikator reklamowy

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Przełącznik identyfikatora reklamowego zmienia się dwiema wartościami; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika (zapis `1`/`1` włącza go, `0`/`0` wyłącza). dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.

## Co zmienia
- Identyfikator reklamowy to oznaczenie, którego aplikacje mogą używać do dopasowywania reklam.
- `HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo` (w silniku `HKU\<SID zalogowanego>`), wartość `Enabled`, **DWord**, `0`.
- `HKCU\Software\Microsoft\Windows\CurrentVersion\CPSS\Store\AdvertisingInfo`, wartość `Value`, **DWord**, `0`; `scope=user`.
- Pozycja zapisuje tylko te dwie wartości i **nie usuwa** wartości `Id` (REG_SZ) z `AdvertisingInfo\Id`, którą przełącznik w Ustawieniach przy wyłączaniu dodatkowo usuwa. W osobnym pomiarze na VM zapis też ją usuwał, więc samych wartości 0/0 w nim nie sprawdzano; sprawdził je test opisany w „Test VM”.

### Działająca alternatywa (opisana, bez własnej pozycji katalogu)
`HKLM\SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo`, `DisabledByGroupPolicy` = DWORD 1: na Home i Pro pokazuje baner „Niektórymi z tych ustawień zarządza Twoja organizacja” i wyszarza przełącznik. Nie wchodzi do katalogu, bo odbiera użytkownikowi możliwość przełączenia (nie odbieramy wyboru).

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (polski Windows), 2026-10-21: `Enabled` = 0, `Value` = 0, **brak** wartości `Id` (wyłączony po konfiguracji z pliku odpowiedzi); oba klucze istnieją. Na świeżej instalacji pozycja może więc od razu wykrywać się jako `Applied`. `original` w katalogu = 0 i 0 (tylko fallback).

## Detekcja i undo
- Detekcja: wszystkie wartości z sekcji „Co zmienia” równe zapisanym -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie); `original` z katalogu to tylko fallback.
- Oba klucze istniały przed apply i zostają.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`.
- Bez ostrzeżeń w katalogu.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: test wychodził od `Enabled` = 1 i `Value` = 1 z testową wartością `Id`. Przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`, a obie wartości wróciły do 1. `Id` i oba klucze zostały bez zmian. Stan po zastosowaniu potwierdził niezależny odczyt.
- Osobny odczyt przełącznika na stronie `ms-settings:privacy-general` (2026-10-21, Home i Pro, przy istniejącym `Id`): przed zastosowaniem (1/1) włączony, po zastosowaniu (0/0) wyłączony, po cofnięciu (1/1) włączony. Na Pro Windows sam zastąpił wtedy testowe `Id` nowym identyfikatorem, między odczytem przed zastosowaniem a odczytem po nim. DSOptimizer `Id` nie zapisuje.

## Obserwacja skutku
- **Home** (polski Windows), 2026-10-21. Metoda: przełącznik identyfikatora reklamowego w Ustawieniach (UI Automation) po zapisie przez API. Wynik: domyślnie już wyłączony (0/0, bez `Id`); zapis 1/1 włącza przełącznik, zapis 0/0 wyłącza. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (polski Windows), 2026-10-21. Ta sama metoda i ten sam wynik.
