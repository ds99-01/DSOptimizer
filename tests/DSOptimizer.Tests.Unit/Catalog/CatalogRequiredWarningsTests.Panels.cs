using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogRequiredWarningsTests
{
    private static IEnumerable<(string Id, string Polish, string English)> PanelsRows()
    {
        yield return ("panels.computer-management", "nie cofa zmian", "doesn't undo changes");
    }
}
