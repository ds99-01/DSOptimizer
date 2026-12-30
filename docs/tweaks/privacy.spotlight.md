# privacy.spotlight – Wyłącz Windows Spotlight (zdjęcia dnia)

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie, z ostrzeżeniem. Nie należy do sugerowanych. Skutek jest: tło pulpitu przestaje być zdjęciem dnia. Cofnięcie usuwa politykę, ale tła „W centrum uwagi Windows” nie przywraca. Ostrzeżenie w katalogu mówi, że zdjęcia dnia trzeba wybrać ponownie w Ustawienia > Personalizacja > Tło.

## Co zmienia
- `HKCU\Software\Policies\Microsoft\Windows\CloudContent` (w silniku `HKU\<SID zalogowanego>`), wartość `DisableWindowsSpotlightFeatures`, **DWord**, ustawiana na `1`; `scope=user`.
- Windows Spotlight to codzienne zdjęcia od Microsoftu na pulpicie, z podpisami i linkami do Binga.
- Skutek widoczny od razu, bez restartu Eksploratora i bez ponownego logowania.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- MS (ADMX/CSP `Experience/AllowWindowsSpotlight`) podaje tę politykę dla Enterprise i Education, a nie dla Pro. Na VM 26H2 skutek na pulpicie był jednak taki sam na Home i Pro, więc liczy się obserwacja.

## Wartości domyślne na świeżym 26H2
Odczyt z VM, 2026-10-21: klucz `...\Policies\Microsoft\Windows\CloudContent` użytkownika i wartość brak (Home i Pro); tło pulpitu = „W centrum uwagi Windows”.

## Detekcja i undo
- Detekcja: `DisableWindowsSpotlightFeatures` = DWORD 1 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie) i usuwa klucz `CloudContent`, jeśli utworzyło go apply (pusty).
- **Undo nie przywraca tła**: po cofnięciu tło zostaje „Obraz”. Rejestr wraca do stanu sprzed zmiany, ale wybór tła w Ustawieniach już nie.

## Ryzyka i ostrzeżenia
- `risk=caution` (cofnięcie nie przywraca całego skutku), `suggested=false`.
- Ostrzeżenie w katalogu: „Cofnięcie nie przywraca zdjęć dnia. Wybierz je potem ponownie w Ustawieniach: Personalizacja > Tło.”
- Skutku na ekranie blokady na Home i Pro nie sprawdzono; opis Microsoftu obejmuje też ekran blokady, ale wymienia tylko Enterprise i Education.
- Ponownego wyboru „W centrum uwagi Windows” po cofnięciu nie sprawdzano: nieaktywowany Windows na VM blokuje personalizację.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt, a po cofnięciu stan był taki jak przed zmianą. Zapis trafił do rejestru zalogowanego użytkownika, nie do HKCU procesu, a klucz `CloudContent` po cofnięciu nie istnieje.
- Test sprawdza rejestr, nie tło (tło: obserwacja niżej).

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), 2026-10-21. Metoda: zrzuty tła pulpitu i Ustawień przed zapisem polityki, po zapisie i po cofnięciu. Wynik: tło przełącza się z „W centrum uwagi Windows” na „Obraz” (znika ikona „Dowiedz się więcej o tym zdjęciu”); **po cofnięciu tło zostaje „Obraz”**. Ekranu blokady nie dało się sprawdzić (nieaktywowany Windows blokuje personalizację).
