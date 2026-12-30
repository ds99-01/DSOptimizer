using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogRequiredWarningsTests
{
    private static IEnumerable<(string Id, string Polish, string English)> SecRows()
    {
        yield return ("sec.bitlocker-prevent-auto", "nie chroni danych", "doesn't protect data");
        yield return ("sec.bitlocker-prevent-auto", "naruszeniem licencji", "license violation");
        yield return ("sec.bitlocker-decrypt-c", "po kradzieży", "is stolen");
        yield return ("sec.bitlocker-decrypt-c", "tego nie cofnie", "can't undo this");
        yield return ("sec.take-ownership-menu", "ochronę pliku", "file's protection");
        yield return ("sec.take-ownership-menu", "stracić dostęp", "lose access");
        yield return ("sec.take-ownership-menu", "nie przywraca", "doesn't restore");
    }
}
