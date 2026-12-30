using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogRequiredWarningsTests
{
    private static IEnumerable<(string Id, string Polish, string English)> ToolsRows()
    {
        yield return ("tools.restart-explorer", "kopiowanie", "copying");
        yield return ("tools.winutil", "cudzy kod", "someone else's code");
        yield return ("tools.winutil", "nie śledzi i nie cofa", "doesn't track or undo");
    }
}
