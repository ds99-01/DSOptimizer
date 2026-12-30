using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogRequiredWarningsTests
{
    private static IEnumerable<(string Id, string Polish, string English)> DiskRows()
    {
        yield return ("disk.hibernation", "niezapisanych danych", "unsaved data");
        yield return ("disk.hibernation", "Przestają działać Szybkie uruchamianie", "Fast startup and hybrid sleep stop working");
        yield return ("disk.ntfs-last-access", "czas ostatniego dostępu", "last access time");
        yield return ("disk.ntfs-8dot3", "krótkich nazw", "short names");
        yield return ("disk.reserved-storage", "aktualizacje mogą", "updates may");
    }
}
