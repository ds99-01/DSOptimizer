using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogRequiredWarningsTests
{
    private static IEnumerable<(string Id, string Polish, string English)> PerfRows()
    {
        yield return ("perf.sysmain", "Microsoft nie podaje skutków", "Microsoft doesn't describe the effects");
        yield return ("perf.paging-executive", "na stałe", "permanently");
        yield return ("perf.vbs-hvci", "Słabsza ochrona jądra", "Weaker protection of the system kernel");
        yield return ("perf.vbs-hvci", "w Zabezpieczeniach Windows", "in Windows Security");
    }
}
