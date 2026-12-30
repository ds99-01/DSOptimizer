using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogRequiredWarningsTests
{
    private static IEnumerable<(string Id, string Polish, string English)> UxRows()
    {
        yield return ("ux.file-extensions", "po kropce", "after the dot");
        yield return ("ux.hidden-files", "których nie znasz", "you don't recognize");
        yield return ("ux.taskbar-end-task", "niezapisane dane", "unsaved data");
    }
}
