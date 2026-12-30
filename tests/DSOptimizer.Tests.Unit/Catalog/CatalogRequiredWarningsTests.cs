using System;
using System.Collections.Generic;
using System.Linq;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using Xunit;

namespace DSOptimizer.Tests.Unit.Catalog;

/// <summary>
/// Ostrzeżenia przed szkodą, które muszą zostać w <c>warnings</c> po każdej zmianie tekstów, po polsku i po angielsku. Wiersz = id i fragment
/// jednego ostrzeżenia w obu językach (wielkość liter bez znaczenia); pozycja z kilkoma szkodami ma kilka wierszy. Fragment wolno zmienić
/// razem z brzmieniem tej samej szkody, a nowe ostrzeżenie dostaje nowy wiersz. Usunięcie wiersza wymaga osobnej decyzji.
/// Wiersze każdej kategorii są w osobnym pliku <c>CatalogRequiredWarningsTests.&lt;Kategoria&gt;.cs</c>.
/// </summary>
public partial class CatalogRequiredWarningsTests
{
    /// <summary>Tyle wierszy jest we wszystkich plikach; mniej = ktoś usunął wiersz, a nie zmienił jego brzmienie. Nowy wiersz podnosi tę liczbę.</summary>
    private const int MinRows = 50;

    private static IEnumerable<(string Id, string Polish, string English)> Rows()
        => PrivacyRows()
            .Concat(PerfRows())
            .Concat(DiskRows())
            .Concat(NetRows())
            .Concat(SecRows())
            .Concat(UxRows())
            .Concat(RepairRows())
            .Concat(ToolsRows())
            .Concat(PanelsRows());

    /// <summary>Wiersze bez pokrycia w katalogu. Uwaga (<c>notes</c>) ani opis nie zastępują ostrzeżenia.</summary>
    private static List<string> Missing(
        IEnumerable<(string Id, string Polish, string English)> rows, IReadOnlyList<TweakDefinition> polish, IReadOnlyList<TweakDefinition> english)
    {
        var missing = new List<string>();
        foreach (var row in rows)
        {
            Check(row.Id, row.Polish, polish, "PL");
            Check(row.Id, row.English, english, "EN");
        }

        return missing;

        void Check(string id, string fragment, IReadOnlyList<TweakDefinition> definitions, string language)
        {
            var item = definitions.SingleOrDefault(d => d.Id == id);
            if (string.IsNullOrWhiteSpace(fragment) || item is null || !item.Warnings.Any(w => w.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                missing.Add(
                    $"{id} ({language}): w warnings nie ma fragmentu „{fragment}”. Fragment wolno zmienić razem z brzmieniem tej samej szkody; usunięcie wiersza wymaga osobnej decyzji.");
            }
        }
    }

    private static (IReadOnlyList<TweakDefinition> Polish, IReadOnlyList<TweakDefinition> English) BuiltIn()
    {
        var polish = CatalogLoader.Load(BuiltInCatalog.Sources);
        using (L.Use(UiLanguage.English))
        {
            return (polish.Definitions, CatalogTranslation.Translate(polish).Definitions);
        }
    }

    [Fact]
    public void BuiltInItems_KeepRequiredWarnings()
    {
        var (polish, english) = BuiltIn();
        var missing = Missing(Rows(), polish, english);
        Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));
        Assert.True(Rows().Distinct().Count() >= MinRows, "Usunięcie wiersza wymaga osobnej decyzji.");
    }

    /// <summary>Każdy wiersz pada w obu językach, gdy ostrzeżenia znikną albo zejdą do uwag i opisu, a błąd podaje id i fragment.</summary>
    [Fact]
    public void EveryRow_FailsWhenWarningIsRemovedOrMovedToNotes()
    {
        var (polish, english) = BuiltIn();
        var changes = new Func<TweakDefinition, TweakDefinition>[]
        {
            d => d with { Warnings = Array.Empty<string>() },
            d => d with { Warnings = Array.Empty<string>(), Notes = d.Warnings, Summary = string.Join(" ", d.Warnings) },
        };
        foreach (var change in changes)
        {
            foreach (var row in Rows())
            {
                var missing = Missing(new[] { row }, polish.Select(change).ToList(), english.Select(change).ToList());
                Assert.Equal(2, missing.Count);
                Assert.StartsWith($"{row.Id} (PL): w warnings nie ma fragmentu „{row.Polish}”", missing[0], StringComparison.Ordinal);
                Assert.StartsWith($"{row.Id} (EN): w warnings nie ma fragmentu „{row.English}”", missing[1], StringComparison.Ordinal);
            }
        }
    }

    [Theory]
    [InlineData("dane przepadną", "data is lost", 0)]
    [InlineData("Dane przepadną", "DATA is lost", 0)]
    [InlineData("dane przepadną", "data is gone", 1)]
    [InlineData("dane znikną", "data is lost", 1)]
    [InlineData("Uwaga", "Note", 2)]
    [InlineData("", " ", 2)]
    public void Missing_FindsLostWarning(string polish, string english, int expected)
    {
        var pl = Item("Kopia nie powstanie.", "Niezapisane dane przepadną.") with { Notes = new[] { "Uwaga." } };
        var en = Item("No copy is made.", "Unsaved data is lost.") with { Notes = new[] { "Note." } };
        var rows = new[] { ("test.item", polish, english) };

        Assert.Equal(expected, Missing(rows, new[] { pl }, new[] { en }).Count);

        // Bez ostrzeżeń albo bez pozycji wiersz zawsze pada.
        Assert.Equal(2, Missing(rows, new[] { Item() }, new[] { Item() }).Count);
        Assert.Equal(2, Missing(rows, Array.Empty<TweakDefinition>(), Array.Empty<TweakDefinition>()).Count);
    }

    private static TweakDefinition Item(params string[] warnings) => new()
    {
        Id = "test.item",
        Category = "test",
        Kind = TweakKind.Tweak,
        Title = "Tytuł",
        Summary = "Opis.",
        Risk = RiskLevel.Safe,
        Scope = TweakScope.Machine,
        Warnings = warnings,
    };
}
