using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogWordingTests
{
    private static IEnumerable<object[]> PerfRows()
    {
        yield return new object[]
        {
            "perf.sysmain", "warning",
            "Według Microsoftu ta usługa poprawia wydajność systemu. Microsoft nie podaje skutków jej wyłączenia.",
            "According to Microsoft, this service improves system performance. Microsoft doesn't describe the effects of turning it off.",
        };
        yield return new object[]
        {
            "perf.paging-executive", "summary",
            "Kod systemu i sterowników zostaje w RAM, zamiast trafiać na dysk. Zysk niepotwierdzony – brak dowodu na różnicę w Windows 11.",
            "System and driver code stays in RAM instead of being moved to disk. The benefit is unconfirmed – no evidence of a difference on Windows 11.",
        };
        yield return new object[]
        {
            "perf.vbs-hvci", "warning",
            "Słabsza ochrona jądra systemu przed złośliwymi sterownikami. Zabezpieczenia Windows pokażą ostrzeżenie.",
            "Weaker protection of the system kernel against malicious drivers. Windows Security will show a warning.",
        };
        yield return new object[]
        {
            "perf.vbs-hvci", "warning",
            "Cofniesz tylko zmianę zrobioną w DSOptimizerze. W innym wypadku włącz ochronę ręcznie w Zabezpieczeniach Windows.",
            "You can undo only a change made in DSOptimizer. Otherwise, turn the protection on by hand in Windows Security.",
        };
    }
}
