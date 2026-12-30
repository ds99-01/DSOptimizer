using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogWordingTests
{
    private static IEnumerable<object[]> RepairRows()
    {
        yield return new object[]
        {
            "repair.network-reset", "warning",
            "Ręcznie ustawiony adres IP, maska i brama znikną. Karta sieciowa pobierze adres automatycznie (DHCP).",
            "A manually set IP address, mask and gateway will be lost. The network adapter will get an address automatically (DHCP).",
        };
        yield return new object[]
        {
            "repair.network-reset", "note",
            "Ręcznie ustawione serwery DNS zostają.",
            "Manually set DNS servers stay.",
        };
        yield return new object[]
        {
            "repair.wu-reset-full", "warning",
            "Usuwa też blokady ustawione celowo przez właściciela komputera. DSOptimizer zapisuje kopię, ale przywraca się ją ręcznie.",
            "Also removes blocks that the computer's owner set on purpose. DSOptimizer saves a backup, but you restore it by hand.",
        };
        yield return new object[]
        {
            "repair.system-files", "note",
            "Zwykle trwa 2–3 min, a gdy pracuje Windows Update, ok. 10 min lub dłużej.",
            "Usually takes 2–3 min, or about 10 min or more when Windows Update is working.",
        };
        yield return new object[]
        {
            "repair.disk-cleanup", "summary",
            "Zwalnia miejsce na dysku C: – usuwa stare pliki tymczasowe, pobrane aktualizacje i zbędne wersje składników Windows. Kosz i Pobrane zostają.",
            "Frees space on the C: drive – deletes old temporary files, downloaded updates and unneeded versions of Windows components. Recycle Bin and Downloads stay.",
        };
        yield return new object[]
        {
            "repair.disk-cleanup", "note",
            "Zwykle trwa poniżej minuty, czasem kilkadziesiąt minut; „Zatrzymaj” działa tylko między krokami.",
            "Usually takes under a minute, sometimes tens of minutes; \"Stop\" works only between steps.",
        };
        yield return new object[]
        {
            "repair.windows-old", "warning",
            "Po usunięciu nie da się wrócić do poprzedniej wersji Windows. Po potwierdzeniu nie da się przerwać.",
            "After removal, you can't go back to the previous version of Windows. Can't be stopped once confirmed.",
        };
        yield return new object[]
        {
            "repair.windows-old", "warning",
            "Windows.old może zawierać twoje stare dokumenty i zdjęcia. Skopiuj je przed usunięciem, bo potem przepadną.",
            "Windows.old may contain your old documents and pictures. Copy them out before removal, or they'll be lost.",
        };
        yield return new object[]
        {
            "repair.system-protection", "warning",
            "Cofnięcie wyłącza ochronę. Bez niej nie utworzysz nowych punktów przywracania ani nie wrócisz do starych.",
            "Undo turns protection off. Without it you can't create new restore points or go back to old ones.",
        };
        yield return new object[]
        {
            "repair.store", "warning",
            "Nieudana próba może zostawić Microsoft Store niezarejestrowany na tym koncie – sklep może się wtedy nie otwierać.",
            "A failed attempt may leave Microsoft Store unregistered on this account – the Store may then not open.",
        };
    }
}
