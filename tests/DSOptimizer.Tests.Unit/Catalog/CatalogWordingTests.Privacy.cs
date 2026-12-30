using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogWordingTests
{
    private static IEnumerable<object[]> PrivacyRows()
    {
        yield return new object[]
        {
            "privacy.diagtrack", "warning",
            "Dane o błędach Windows Update mogą przestać być wysyłane. Microsoft nie opisuje wyłączania tej usługi.",
            "Windows Update failure data may stop being sent. Microsoft doesn't document turning this service off.",
        };
        yield return new object[]
        {
            "privacy.start-track-progs", "warning",
            "W ustawieniach menu Start nie da się już włączyć pola „Pokaż najczęściej używane aplikacje”.",
            "In the Start menu settings, \"Show most used apps\" can no longer be turned on.",
        };
        yield return new object[]
        {
            "privacy.online-speech", "warning",
            "Według Windows nie użyjesz wtedy aplikacji, które korzystają z rozpoznawania mowy online firmy Microsoft.",
            "According to Windows, you then can't use apps that rely on Microsoft's online speech recognition.",
        };
        yield return new object[]
        {
            "privacy.inking-typing-improve", "warning",
            "Według Windows słownik niestandardowy zostanie wyczyszczony. Cofnięcie może go nie przywrócić.",
            "According to Windows, the custom typing and handwriting dictionary will be cleared. Undo may not bring it back.",
        };
        yield return new object[]
        {
            "privacy.edge-diagnostic-data", "warning",
            "Wyłącza także dane wymagane, czego Microsoft nie zaleca.",
            "It also turns off required data, which Microsoft doesn't recommend.",
        };
        yield return new object[]
        {
            "privacy.diagtrack", "note",
            "Nie gwarantuje, że Windows przestanie wysyłać dane diagnostyczne.",
            "It doesn't guarantee that Windows stops sending diagnostic data.",
        };
        yield return new object[]
        {
            "privacy.diagnostic-data-required", "note",
            "To ograniczenie, a nie wyłączenie – Microsoft nadal otrzymuje dane wymagane.",
            "This is a limit, not a shutoff – Microsoft still receives required data.",
        };
        yield return new object[]
        {
            "privacy.spotlight", "warning",
            "Cofnięcie nie przywraca zdjęć dnia. Wybierz je potem ponownie w Ustawieniach: Personalizacja > Tło.",
            "Undo doesn't bring back the pictures of the day. Choose them again in Settings > Personalization > Background.",
        };
        yield return new object[]
        {
            "privacy.toast-backup-reminder", "warning",
            "Zostaw przypomnienia o kopii zapasowej, jeśli nie robisz kopii w inny sposób.",
            "Keep backup reminders on if you don't back up in another way.",
        };
        yield return new object[]
        {
            "privacy.start-recommended-section", "note",
            "W niektórych wersjach Windows 11 sekcja może zostać.",
            "In some Windows 11 versions the section may stay.",
        };
        yield return new object[]
        {
            "privacy.spotlight", "description",
            "Opis Microsoftu obejmuje też ekran blokady, ale wymienia tylko Enterprise i Education; na Home i Pro ekranu blokady nie sprawdzono.",
            "Microsoft's description says this also covers the lock screen but lists only Enterprise and Education; on Home and Pro the lock screen wasn't checked.",
        };
    }
}
