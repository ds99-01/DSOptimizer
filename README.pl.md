<p align="center">
  <img src="docs/images/dsoptimizer-privacy-pl.png" alt="Okno DSOptimizera: strona „Prywatność i AI” ze stanem każdej pozycji i opisem wybranej" width="860">
</p>

<h1 align="center">DSOptimizer</h1>

<p align="center">
Darmowy program z otwartym kodem do porządków w świeżym Windows 11.<br>
Usuwa zbędne aplikacje, wyłącza reklamy, telemetrię i funkcje AI, a stan każdego ustawienia pokazuje przed zmianą.
</p>

<div align="center">

**Wersja na 2027 rok.** Sprawdzona na Windows 11 26H2.

</div>

<p align="center">
  <a href="https://github.com/ds99-01/DSOptimizer/releases/latest"><b>Pobierz</b></a> &nbsp;·&nbsp;
  <a href="https://dsoptimizer.com/pl/">Strona</a> &nbsp;·&nbsp;
  <a href="https://dsoptimizer.com/pl/dokumentacja/">Opis każdej pozycji</a> &nbsp;·&nbsp;
  <a href="README.md">English</a>
</p>

<p align="center">
  <a href="https://github.com/ds99-01/DSOptimizer/releases/latest"><img alt="Najnowsze wydanie" src="https://img.shields.io/github/v/release/ds99-01/DSOptimizer?label=wydanie"></a>
  <a href="LICENSE"><img alt="Licencja: MPL 2.0" src="https://img.shields.io/badge/licencja-MPL%202.0-blue"></a>
</p>

## Jak to działa

1. **Najpierw tylko sprawdza.** Pozycje, które są już ustawione na tym komputerze, mają oznaczenie „Zastosowane”. Nic nie jest zaznaczone i nic się jeszcze nie zmienia.
2. **Ty wybierasz.** Zaznaczasz pozycje albo klikasz „Zaznacz sugerowane”. Przy każdej pozycji jest napisane, co się zmieni, a gdy zmiana może zaszkodzić, także ostrzeżenie.
3. **Zmienia i zapisuje.** Przed zastosowaniem ustawień próbuje utworzyć punkt przywracania. Zmiany ustawień i autostartu trafiają do historii zmian, gdzie możesz je cofnąć. Usunięć aplikacji, napraw i kilku jednorazowych działań cofnąć się nie da, a program mówi to, zanim je uruchomisz.

Poza ustawieniami prywatności i AI program usuwa preinstalowane aplikacje, instaluje popularne programy przez winget, zarządza autostartem i uruchamia typowe naprawy, takie jak reset Windows Update i naprawa plików systemowych. Pełna lista jest w [szczegółach](docs/readme/details.pl.md#co-jest-w-programie).

## Dowody zamiast obietnic

| Twierdzenie | Jak to sprawdzić |
|---|---|
| Bez telemetrii i bez samodzielnych aktualizacji | [Pomiar sieci, wersja 4.0.9](docs/zrodla/2026-12-28-v4-0-9-pomiar-sieci.md): przy otwartym oknie jedynym połączeniem jest sprawdzenie wersji na `api.github.com`, a po jego wyłączeniu żadnego |
| Pobrany plik to ten, który został zbudowany | `SHA256SUMS.txt` w każdym wydaniu |
| Microsoft Defender go nie blokuje | VirusTotal, wersja 4.0.9: [`DSOptimizer.exe`](https://www.virustotal.com/gui/file/a77a058bbd96f7da8e51969d7774fa70908b2a49bbdba3cdbf280d22108dd2b8) 0/70, [zip](https://www.virustotal.com/gui/file/eeeb15df20c45f2588e4b093864b3e21446acd59500a61d9be9d7b613ce2054d) 0/67, [instalator](https://www.virustotal.com/gui/file/6486323c28bf60c6153bdd1e866bd43729b249ab30116b5f21a0544dbe2e3265) 4/70 (Arctic Wolf, DeepInstinct, SecureAge, Skyhigh; bez Microsoft Defendera). Na VM: [raport antywirusowy, wersja 4.0.1](docs/zrodla/2026-10-30-v4-0-1-raport-antywirus.md), Defender z aktualnymi sygnaturami i ochroną w chmurze nie zablokował żadnego z 18 sprawdzanych kroków (Windows 11 Pro, zip) |
| Kod można przeczytać i zbudować | To repozytorium, MPL 2.0: `dotnet build DSOptimizer.sln -c Release` |
| Nie rusza Defendera, UAC ani SmartScreen | [Strona Bezpieczeństwo](https://dsoptimizer.com/pl/bezpieczenstwo/) |

## Pobieranie

| Plik | Co to jest |
|---|---|
| `DSOptimizer-<wersja>.zip` | Wersja przenośna: rozpakuj i uruchom, także z pendrive’a |
| `DSOptimizer-<wersja>-setup.exe` | Instalator do Program Files, ze skrótami w Menu Start i na pulpicie |

Windows 11 x64 i konto administratora. Sprawdzone na Windows 11 26H2 Home i Pro, po polsku i po angielsku.
Porównaj plik z `SHA256SUMS.txt` z tego samego wydania: `Get-FileHash .\DSOptimizer-<wersja>.zip`.

> [!NOTE]
> Pliki nie mają jeszcze podpisu cyfrowego, więc przy pierwszym uruchomieniu Windows pokaże „System Windows ochronił ten komputer”.
> Sprawdź sumę kontrolną, potem kliknij „Więcej informacji” i „Uruchom mimo to”.

## Więcej

- [Szczegóły](docs/readme/details.pl.md): język, wymagania, pobieranie i instalator, prywatność, co da się cofnąć, a co nie
- [Tryb wiersza poleceń](docs/readme/cli.pl.md): polecenia, kody wyjścia, raport JSON, budowanie ze źródeł
- [Opis każdej pozycji](https://dsoptimizer.com/pl/dokumentacja/): co zmienia, ryzyko, szczegóły techniczne
- [Współpraca](CONTRIBUTING.md) i [zasady bezpieczeństwa](SECURITY.md) (po angielsku, z częścią po polsku): zgłaszanie błędów i podatności, zasady pozycji katalogu

## Licencja

Mozilla Public License 2.0, zobacz [LICENSE](LICENSE). Nazwa DSOptimizer i znak DŚO nie są objęte licencją; zmienione wersje muszą mieć inną nazwę. Ikony programów nie są objęte licencją MPL 2.0 tego repozytorium; prawa do nich mają ich właściciele.
Biblioteki i czcionki innych autorów: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

Autor: Dawid Świeboda ([github.com/ds99-01](https://github.com/ds99-01)). Pytania: [kontakt@dsoptimizer.com](mailto:kontakt@dsoptimizer.com) · Bezpieczeństwo: [security@dsoptimizer.com](mailto:security@dsoptimizer.com) · Wsparcie: [buycoffee.to](https://buycoffee.to/dsoptimizer) albo [GitHub Sponsors](https://github.com/sponsors/ds99-01), dobrowolne, niczego nie odblokowuje.
