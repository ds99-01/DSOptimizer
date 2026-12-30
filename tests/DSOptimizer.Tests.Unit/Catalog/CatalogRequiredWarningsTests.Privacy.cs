using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogRequiredWarningsTests
{
    private static IEnumerable<(string Id, string Polish, string English)> PrivacyRows()
    {
        yield return ("privacy.spotlight", "nie przywraca zdjęć dnia", "doesn't bring back the pictures of the day");
        yield return ("privacy.diagtrack", "dane o błędach Windows Update", "Windows Update failure data");
        yield return ("privacy.toast-backup-reminder", "Przypomnienia o kopii zapasowej", "Backup reminders");
        yield return ("privacy.start-track-progs", "najczęściej używane aplikacje", "most used apps");
        yield return ("privacy.online-speech", "rozpoznawania mowy online", "online speech recognition");
        yield return ("privacy.inking-typing-improve", "słownik niestandardowy", "handwriting dictionary");
        yield return ("privacy.edge-diagnostic-data", "czego Microsoft nie zaleca", "which Microsoft doesn't recommend");
    }
}
