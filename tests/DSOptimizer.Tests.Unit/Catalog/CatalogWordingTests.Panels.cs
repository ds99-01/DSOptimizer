using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogWordingTests
{
    private static IEnumerable<object[]> PanelsRows()
    {
        yield return new object[]
        {
            "panels.devices-printers", "note",
            "Wymaga Eksploratora zalogowanego konta – gdy DSOptimizer działa na innym koncie administratora, kończy się błędem.",
            "Needs File Explorer running for the signed-in account – if DSOptimizer runs under another administrator account, the item fails.",
        };
    }
}
