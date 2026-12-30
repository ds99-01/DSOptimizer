using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogRequiredWarningsTests
{
    private static IEnumerable<(string Id, string Polish, string English)> RepairRows()
    {
        yield return ("repair.network-reset", "adres IP", "IP address");
        yield return ("repair.network-reset", "VPN", "VPN");
        yield return ("repair.wu-reset", "Historia aktualizacji", "Update history");
        yield return ("repair.wu-reset-full", "blokady", "blocks");
        yield return ("repair.wu-reset-full", "przywraca się ją ręcznie", "restore it by hand");
        yield return ("repair.wu-reset-full", "Historia aktualizacji", "Update history");
        yield return ("repair.restore-point", "kopią dokumentów", "personal documents");
        yield return ("repair.windows-old", "stare dokumenty", "old documents");
        yield return ("repair.windows-old", "poprzedniej wersji Windows", "previous version of Windows");
        yield return ("repair.windows-old", "nie da się przerwać", "Can't be stopped");
        yield return ("repair.system-protection", "Cofnięcie wyłącza ochronę", "Undo turns protection off");
        yield return ("repair.store", "niezarejestrowany", "unregistered");
    }
}
