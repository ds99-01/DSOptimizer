using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogWordingTests
{
    private static IEnumerable<object[]> ToolsRows()
    {
        yield return new object[]
        {
            "tools.restart-explorer", "warning",
            "Otwarte okna Eksploratora plików mogą się zamknąć, a trwające w nich kopiowanie zostanie przerwane.",
            "Open File Explorer windows may close, and copying in progress in them will be interrupted.",
        };
        yield return new object[]
        {
            "tools.netfx35", "note",
            "Potrzebny internet. Zwykle trwa kilka minut, czasem dłużej; nie da się przerwać.",
            "Needs internet. Usually takes a few minutes, sometimes longer; it can't be stopped.",
        };
        yield return new object[]
        {
            "tools.winutil", "summary",
            "Otwiera w osobnym oknie WinUtil – narzędzie innego autora do zmian w Windows. Skutek zależy od tego, co w nim klikniesz.",
            "Opens WinUtil in a separate window – another author's tool for making changes to Windows. What changes depends on what you click in it.",
        };
    }
}
