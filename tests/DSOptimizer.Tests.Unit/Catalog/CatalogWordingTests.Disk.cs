using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogWordingTests
{
    private static IEnumerable<object[]> DiskRows()
    {
        yield return new object[]
        {
            "disk.hibernation", "warning",
            "Bez hibernacji brak zasilania w uśpieniu (np. rozładowana bateria laptopa) grozi utratą niezapisanych danych.",
            "Without hibernation, losing power during sleep, such as when a laptop battery runs out, can cause loss of unsaved data.",
        };
        yield return new object[]
        {
            "disk.hibernation", "warning",
            "Przestają działać Szybkie uruchamianie i hybrydowy stan uśpienia.",
            "Fast startup and hybrid sleep stop working.",
        };
        yield return new object[]
        {
            "disk.ntfs-8dot3", "warning",
            "Starsze programy, instalatory i kopie zapasowe, które używają krótkich nazw, mogą przestać działać.",
            "Older programs, installers and backups that rely on short names may stop working.",
        };
    }
}
