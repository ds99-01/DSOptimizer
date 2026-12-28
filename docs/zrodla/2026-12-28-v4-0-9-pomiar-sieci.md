# Wersja 4.0.9 – pomiar połączeń sieciowych programu

Stan: 2026-12-28. Pomiar jak dla [wersji 4.0.6](2026-11-08-v4-0-6-pomiar-sieci.md), powtórzony na wydaniu 4.0.9 w mniejszym zakresie:
jedna VM i archiwum przenośne. Metodę, kontrole i kryteria opisuje [raport wersji 4.0.3](2026-11-01-v4-0-3-pomiar-sieci.md). Skrypt:
`tests/vm/explore/Invoke-NetExploration.ps1 -Scenario start-on,start-off,cli`.

## Warunki pomiaru

- VM `DSO-EN-Pro` (Windows 11 Pro 26H2, angielski), punkt kontrolny `czysta-26H2` (26300.9457), cofany przed każdym scenariuszem.
- Artefakt z wydania 4.0.9, równy `SHA256SUMS.txt`: `DSOptimizer-4.0.9.zip`, 4 043 495 B, SHA256 `eeeb15df…2054d`. Program zgłosił
  wersję 4.0.9.0.
- Scenariusze: `start-on` (okno i przejście po wszystkich stronach bez uruchamiania akcji, sprawdzanie wersji domyślnie włączone),
  `start-off` (to samo ze sprawdzaniem wyłączonym), `cli` (`--list-install` i `--list-apps`).

## Wyniki

Wszystkie 3 przebiegi zaliczone: 0 utraconych buforów i zdarzeń, ruch kontrolny widoczny w śladzie.

| Scenariusz | Połączenia drzewa programu | DNS drzewa programu |
|---|---|---|
| start-on | 1: TCP 140.82.121.6:443, `api.github.com` | `api.github.com` |
| start-off | 0 | 0 |
| cli | 0 | 0 |

Wynik jest taki sam jak w 4.0.6: przy otwartym oknie jedynym połączeniem jest sprawdzenie wersji na `api.github.com`, a po jego
wyłączeniu i w trybie wiersza poleceń nie ma żadnych.

## Instalator

`Invoke-InstallerExploration.ps1` na tej samej VM, pliki z wydania: aktualizacja z 4.0.8 do 4.0.9 (13/13), instalacja i
odinstalowanie (1/1), instalacja przy działającym programie (18/18), kreator po polsku (6/6) i po angielsku (6/6).

## Ograniczenia

- Obowiązują ograniczenia z [raportu wersji 4.0.3](2026-11-01-v4-0-3-pomiar-sieci.md#ograniczenia): mierzone jest tylko drzewo procesów
  programu, a przejście po stronach nie uruchamia akcji (instalacji, napraw).
- Jeden przebieg każdego scenariusza. Windows Home, polski Windows i wersja z instalatora nie były tym razem mierzone.
